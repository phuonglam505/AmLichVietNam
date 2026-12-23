using System.Windows.Media.Imaging;

namespace AmLichDesktop.Services;

public sealed record BackgroundOption(int Index, string Title, string ResourceUri);

public static class BackgroundService
{
    public const int TotalCount = 30;
    private static readonly Random Rng = new();

    public static readonly IReadOnlyList<BackgroundOption> AllBackgrounds =
    [
        new(1,  "01. Vịnh Hạ Long bình minh",             UriFor(1)),
        new(2,  "02. Hồ Hoàn Kiếm & Tháp Rùa thu vàng",   UriFor(2)),
        new(3,  "03. Ruộng bậc thang Mù Cang Chải",       UriFor(3)),
        new(4,  "04. Chùa Một Cột & Đầm Sen Hà Nội",      UriFor(4)),
        new(5,  "05. Non nước Tràng An – Ninh Bình",      UriFor(5)),
        new(6,  "06. Khuê Văn Các – Văn Miếu cổ kính",    UriFor(6)),
        new(7,  "07. Phố cổ Hội An đêm đèn lồng",         UriFor(7)),
        new(8,  "08. Ngọ Môn – Cố đô Huế hoàng hôn",      UriFor(8)),
        new(9,  "09. Chùa Thiên Mụ bên sông Hương",       UriFor(9)),
        new(10, "10. Cầu Vàng Bà Nà trong biển mây",      UriFor(10)),
        new(11, "11. Tháp Chăm cổ nắng chiều",            UriFor(11)),
        new(12, "12. Đèo Hải Vân biển xanh mây trắng",    UriFor(12)),
        new(13, "13. Chợ nổi Cái Răng bình minh",         UriFor(13)),
        new(14, "14. Đồng sen Đồng Tháp Mười",            UriFor(14)),
        new(15, "15. Rừng tràm Trà Sư xanh mướt",         UriFor(15)),
        new(16, "16. Cánh đồng lúa chín miền Tây",        UriFor(16)),
        new(17, "17. Rặng dừa sông nước Bến Tre",         UriFor(17)),
        new(18, "18. Hoàng hôn biển vàng Phú Quốc",       UriFor(18)),
        new(19, "19. Trống Đồng Đông Sơn sơn mài",        UriFor(19)),
        new(20, "20. Hoa Sen vàng trên lụa đỏ",           UriFor(20)),
        new(21, "21. Hoa Mai vàng Tết phương Nam",        UriFor(21)),
        new(22, "22. Hoa Đào hồng & Cành Trúc",           UriFor(22)),
        new(23, "23. Đèn lồng Trung Thu & Trăng Rằm",     UriFor(23)),
        new(24, "24. Mây Ngũ Sắc & Hạc cổ truyền",        UriFor(24)),
        new(25, "25. Rừng tre trúc tranh thủy mặc",       UriFor(25)),
        new(26, "26. Nón lá & Áo dài bên đầm sen",        UriFor(26)),
        new(27, "27. Đồi chè Mộc Châu sương mai",         UriFor(27)),
        new(28, "28. Rừng thông & Dã quỳ Đà Lạt",         UriFor(28)),
        new(29, "29. Cây đa, bến nước, sân đình",         UriFor(29)),
        new(30, "30. Pháo hoa đêm Giao Thừa",             UriFor(30))
    ];

    private static string UriFor(int index) =>
        $"pack://application:,,,/Assets/Backgrounds/bg_{index:00}.jpg";

    public static BackgroundOption GetByIndex(int index)
    {
        int clamped = Math.Clamp(index, 1, TotalCount);
        return AllBackgrounds[clamped - 1];
    }

    public static int PickRandomIndex(int? excludeIndex = null)
    {
        if (excludeIndex is >= 1 and <= TotalCount)
        {
            int next = Rng.Next(1, TotalCount);
            return next >= excludeIndex.Value ? next + 1 : next;
        }
        return Rng.Next(1, TotalCount + 1);
    }

    public static BitmapImage? LoadBitmap(int index, int decodePixelWidth = 440)
    {
        try
        {
            var option = GetByIndex(index);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(option.ResourceUri, UriKind.Absolute);
            bmp.DecodePixelWidth = decodePixelWidth;
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
