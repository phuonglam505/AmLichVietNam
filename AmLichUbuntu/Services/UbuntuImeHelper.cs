using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace AmLichUbuntu.Services;

/// <summary>
/// Prevents Ubuntu Vietnamese IME (IBus-Bamboo / IBus-Unikey / Fcitx5) preedit composition
/// from being lost when moving the mouse, clicking another control, or clicking Save without
/// pressing Tab/Space first — while keeping Tab/Space/Enter commits 100% duplication-free.
/// </summary>
public static class UbuntuImeHelper
{
    private sealed class ImeState
    {
        public TextPresenter? Presenter;
        public string? LastPreedit;
        public string LastBaseText = string.Empty;
        public int LastPreeditCaret;
        public DateTime LastDeleteKeyUtc = DateTime.MinValue;
        public bool IsCommitting;
    }

    private static readonly ConditionalWeakTable<TextBox, ImeState> States = new();

    public static void Attach(TextBox textBox)
    {
        var state = States.GetOrCreateValue(textBox);

        textBox.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key is Key.Back or Key.Delete or Key.Escape)
            {
                state.LastDeleteKeyUtc = DateTime.UtcNow;
                state.LastPreedit = null;
            }
        }, RoutingStrategies.Tunnel, handledEventsToo: true);

        textBox.TemplateApplied += (_, _) => BindPresenter(textBox, state);
        textBox.AttachedToVisualTree += (_, _) => BindPresenter(textBox, state);

        textBox.LostFocus += (_, _) => CommitPendingPreedit(textBox);

        BindPresenter(textBox, state);
    }

    private static void BindPresenter(TextBox textBox, ImeState state)
    {
        var presenter = textBox.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault();
        if (presenter is null || ReferenceEquals(presenter, state.Presenter)) return;

        state.Presenter = presenter;
        presenter.PropertyChanged += (_, e) =>
        {
            if (state.IsCommitting) return;
            if (e.Property != TextPresenter.PreeditTextProperty) return;

            string? currentPreedit = presenter.PreeditText;
            if (!string.IsNullOrEmpty(currentPreedit))
            {
                state.LastPreedit = currentPreedit;
                state.LastBaseText = textBox.Text ?? string.Empty;
                state.LastPreeditCaret = Math.Clamp(textBox.CaretIndex, 0, state.LastBaseText.Length);
                return;
            }

            // Preedit transitioned from non-empty -> empty.
            // Wait until Background priority so any normal IBus CommitText event in the same
            // input frame updates TextBox.Text first; if TextBox.Text is STILL unchanged and
            // user did not press Backspace/Delete/Escape, commit the dropped preedit safely!
            string? droppedPreedit = state.LastPreedit;
            string expectedBase = state.LastBaseText;
            int expectedCaret = state.LastPreeditCaret;
            if (string.IsNullOrEmpty(droppedPreedit)) return;

            Dispatcher.UIThread.Post(() =>
            {
                if (state.IsCommitting) return;
                if ((DateTime.UtcNow - state.LastDeleteKeyUtc).TotalMilliseconds < 350)
                {
                    state.LastPreedit = null;
                    return;
                }

                // If IBus already committed via Space/Tab/Enter, TextBox.Text has changed -> do nothing!
                string currentText = textBox.Text ?? string.Empty;
                if (!string.Equals(currentText, expectedBase, StringComparison.Ordinal))
                {
                    state.LastPreedit = null;
                    return;
                }

                // If a new preedit already started, leave it alone
                if (!string.IsNullOrEmpty(state.Presenter?.PreeditText))
                    return;

                // Preedit was aborted/dropped by pointer/focus reset -> commit it into TextBox.Text
                InsertCommittedText(textBox, state, droppedPreedit, expectedCaret);
            }, DispatcherPriority.Background);
        };
    }

    public static void CommitPendingPreedit(TextBox textBox)
    {
        if (!States.TryGetValue(textBox, out var state)) return;
        if (state.IsCommitting) return;

        if (state.Presenter is null) BindPresenter(textBox, state);

        string? livePreedit = state.Presenter?.PreeditText;
        if (!string.IsNullOrEmpty(livePreedit))
        {
            int caret = Math.Clamp(textBox.CaretIndex, 0, (textBox.Text ?? string.Empty).Length);
            InsertCommittedText(textBox, state, livePreedit, caret);
            return;
        }

        if (!string.IsNullOrEmpty(state.LastPreedit) &&
            (DateTime.UtcNow - state.LastDeleteKeyUtc).TotalMilliseconds >= 350 &&
            string.Equals(textBox.Text ?? string.Empty, state.LastBaseText, StringComparison.Ordinal))
        {
            InsertCommittedText(textBox, state, state.LastPreedit, state.LastPreeditCaret);
        }
    }

    private static void InsertCommittedText(TextBox textBox, ImeState state, string toCommit, int caretIndex)
    {
        state.IsCommitting = true;
        try
        {
            string existing = textBox.Text ?? string.Empty;
            int pos = Math.Clamp(caretIndex, 0, existing.Length);
            string updated = existing.Insert(pos, toCommit);

            if (state.Presenter is not null)
            {
                state.Presenter.PreeditText = null;
            }

            textBox.Text = updated;
            textBox.CaretIndex = pos + toCommit.Length;
            state.LastPreedit = null;
            state.LastBaseText = updated;
            state.LastPreeditCaret = textBox.CaretIndex;
        }
        finally
        {
            state.IsCommitting = false;
        }
    }
}
