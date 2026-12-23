namespace AmLichDesktop.Services;

public enum LunarFestivalTier
{
    None,
    TraditionalTet,
    VietnamObservance,
    NationalHoliday,
    TetNguyenDan
}

public enum FestivalMood
{
    /// <summary>Tết Nguyên Đán, Giao Thừa, Ông Táo — Hoa mai vàng &amp; sắc đỏ xuân</summary>
    TetSpring,

    /// <summary>Quốc lễ &amp; ngày lịch sử hào hùng — Ngôi sao vàng &amp; sắc đỏ cờ</summary>
    NationalPride,

    /// <summary>Tri ân &amp; tưởng niệm trang nghiêm (27/7, Giỗ Tổ 10/3, Vu Lan, Phật Đản) — Hoa sen &amp; ánh nến thành kính</summary>
    SolemnGratitude,

    /// <summary>Văn hóa, giáo dục, nghề nghiệp (24/11, 20/11, 27/2, 21/4...) — Hoa sen &amp; sắc ngọc/vàng văn hiến</summary>
    CulturalHeritage,

    /// <summary>Tết Trung Thu, Nguyên Tiêu — Trăng rằm &amp; đèn lồng trên nền đêm xanh</summary>
    MoonlightLantern,

    /// <summary>Phụ nữ, Gia đình, Thiếu nhi (8/3, 20/10, 28/6, 1/6) — Hoa &amp; trái tim sắc hồng ấm áp</summary>
    WarmCelebration,

    /// <summary>Giáng sinh (24–25/12) — Bông tuyết &amp; sắc xanh thông Noel</summary>
    WinterChristmas
}

public sealed record LunarFestivalInfo(
    LunarFestivalTier Tier,
    FestivalMood Mood,
    string BadgeTitle,
    string GreetingLine,
    string? ShortLunarLabel = null,
    bool IsSolarHighlight = false);

public static class HolidayService
{
    private static readonly Dictionary<(int Day, int Month), string> SolarHolidays = new()
    {
        [(1, 1)] = "Tết Dương lịch (Nghỉ lễ)",
        [(3, 2)] = "Ngày thành lập Đảng CSVN",
        [(14, 2)] = "Lễ Tình nhân (Valentine)",
        [(27, 2)] = "Ngày Thầy thuốc Việt Nam",
        [(8, 3)] = "Quốc tế Phụ nữ",
        [(26, 3)] = "Ngày thành lập Đoàn TNCS HCM",
        [(21, 4)] = "Ngày Sách & Văn hóa đọc VN",
        [(30, 4)] = "Giải phóng miền Nam (Nghỉ lễ)",
        [(1, 5)] = "Quốc tế Lao động (Nghỉ lễ)",
        [(7, 5)] = "Chiến thắng Điện Biên Phủ",
        [(19, 5)] = "Ngày sinh Chủ tịch Hồ Chí Minh",
        [(1, 6)] = "Quốc tế Thiếu nhi",
        [(21, 6)] = "Ngày Báo chí Cách mạng VN",
        [(28, 6)] = "Ngày Gia đình Việt Nam",
        [(27, 7)] = "Ngày Thương binh – Liệt sĩ",
        [(19, 8)] = "Cách mạng Tháng Tám & CAND",
        [(2, 9)] = "Quốc khánh Việt Nam (Nghỉ lễ)",
        [(10, 10)] = "Giải phóng Thủ đô",
        [(13, 10)] = "Ngày Doanh nhân Việt Nam",
        [(20, 10)] = "Ngày Phụ nữ Việt Nam",
        [(9, 11)] = "Ngày Pháp luật Việt Nam",
        [(18, 11)] = "Ngày truyền thống MTTQ VN",
        [(20, 11)] = "Ngày Nhà giáo Việt Nam",
        [(23, 11)] = "Ngày Di sản Văn hóa Việt Nam",
        [(24, 11)] = "Ngày Văn hóa Việt Nam (Nghỉ lễ)",
        [(1, 12)] = "Ngày Thế giới phòng chống AIDS",
        [(19, 12)] = "Ngày Toàn quốc kháng chiến",
        [(22, 12)] = "Ngày thành lập QĐND Việt Nam",
        [(24, 12)] = "Đêm Giáng sinh",
        [(25, 12)] = "Lễ Giáng sinh"
    };

    private static readonly Dictionary<(int Day, int Month), string> LunarHolidays = new()
    {
        [(1, 1)] = "Tết Nguyên Đán · Mùng 1 (Nghỉ lễ)",
        [(2, 1)] = "Tết Nguyên Đán · Mùng 2 (Nghỉ lễ)",
        [(3, 1)] = "Tết Nguyên Đán · Mùng 3 (Nghỉ lễ)",
        [(4, 1)] = "Tết Nguyên Đán · Mùng 4",
        [(5, 1)] = "Tết Nguyên Đán · Mùng 5",
        [(15, 1)] = "Rằm tháng Giêng (Tết Nguyên Tiêu)",
        [(3, 3)] = "Tết Hàn Thực",
        [(10, 3)] = "Giỗ Tổ Hùng Vương (Nghỉ lễ)",
        [(15, 4)] = "Đại lễ Phật Đản",
        [(5, 5)] = "Tết Đoan Ngọ",
        [(7, 7)] = "Lễ Thất Tịch",
        [(15, 7)] = "Lễ Vu Lan (Rằm tháng Bảy)",
        [(15, 8)] = "Tết Trung Thu",
        [(9, 9)] = "Tết Trùng Cửu",
        [(10, 10)] = "Tết Trùng Thập (Cơm mới)",
        [(23, 12)] = "Ông Công Ông Táo"
    };

    public static string? GetHolidayName(
        DateTime solarDate,
        int lunarDay,
        int lunarMonth,
        bool isLeapMonth,
        bool isLunarNewYearsEve)
    {
        var names = new List<string>();

        if (!isLeapMonth && LunarHolidays.TryGetValue((lunarDay, lunarMonth), out string? lunarName))
        {
            names.Add(lunarName);
        }
        else if (isLunarNewYearsEve)
        {
            names.Add("Đêm Giao Thừa (Tất Niên)");
        }

        if (SolarHolidays.TryGetValue((solarDate.Day, solarDate.Month), out string? solarName))
        {
            names.Add(solarName);
        }

        return names.Count > 0 ? string.Join(" · ", names) : null;
    }

    /// <summary>
    /// Identifies Vietnamese Lunar Tết, official National Public Holidays (Nghỉ lễ),
    /// and major Vietnamese commemorative/appreciation days so both the Hero Card and
    /// Monthly Calendar highlight them specially.
    /// </summary>
    public static LunarFestivalInfo? GetFestivalInfo(DateTime solarDate, Models.LunarDate lunar)
    {
        var lunarFest = GetLunarFestivalInfo(lunar);
        if (lunarFest is { Tier: LunarFestivalTier.TetNguyenDan })
        {
            return lunarFest;
        }

        var solarFest = GetSolarHolidayFestivalInfo(solarDate);
        if (solarFest is { Tier: LunarFestivalTier.NationalHoliday })
        {
            return solarFest;
        }

        // Traditional Lunar Tết (Giỗ Tổ Hùng Vương, Trung Thu, Vu Lan, Nguyên Tiêu, Ông Táo...)
        if (lunarFest is not null)
        {
            return lunarFest;
        }

        return solarFest;
    }

    public static LunarFestivalInfo? GetSolarHolidayFestivalInfo(DateTime solarDate)
    {
        return (solarDate.Day, solarDate.Month) switch
        {
            // --- Official National Public Holidays (Nghỉ lễ chính thức) ---
            (1, 1) => new LunarFestivalInfo(
                LunarFestivalTier.NationalHoliday,
                FestivalMood.TetSpring,
                $"TẾT DƯƠNG LỊCH · CHÚC MỪNG NĂM MỚI {solarDate.Year}",
                "Khởi đầu năm mới tràn đầy năng lượng · Bình an, hạnh phúc và thành công",
                IsSolarHighlight: true),
            (30, 4) => new LunarFestivalInfo(
                LunarFestivalTier.NationalHoliday,
                FestivalMood.NationalPride,
                "GIẢI PHÓNG MIỀN NAM · THỐNG NHẤT ĐẤT NƯỚC (30/4)",
                "Kỷ niệm Đại thắng mùa Xuân · Tự hào non sông thống nhất Việt Nam",
                IsSolarHighlight: true),
            (1, 5) => new LunarFestivalInfo(
                LunarFestivalTier.NationalHoliday,
                FestivalMood.NationalPride,
                "NGÀY QUỐC TẾ LAO ĐỘNG · 01/05",
                "Tôn vinh giá trị lao động · Chúc kỳ nghỉ lễ vui vẻ, trọn vẹn bình an",
                IsSolarHighlight: true),
            (2, 9) => new LunarFestivalInfo(
                LunarFestivalTier.NationalHoliday,
                FestivalMood.NationalPride,
                "QUỐC KHÁNH NƯỚC CHXHCN VIỆT NAM · 02/09",
                "Tự hào Tổ quốc Việt Nam · Độc lập – Tự do – Hạnh phúc",
                IsSolarHighlight: true),
            (24, 11) => new LunarFestivalInfo(
                LunarFestivalTier.NationalHoliday,
                FestivalMood.CulturalHeritage,
                "NGÀY VĂN HÓA VIỆT NAM · 24/11 (NGHỈ LỄ)",
                "Tôn vinh bản sắc dân tộc · Gìn giữ và lan tỏa tinh hoa văn hóa Việt Nam",
                IsSolarHighlight: true),

            // --- Historical & National Pride Days ---
            (3, 2) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.NationalPride,
                "NGÀY THÀNH LẬP ĐẢNG CSVN · 03/02",
                "Tự hào chặng đường lịch sử vẻ vang của dân tộc Việt Nam",
                IsSolarHighlight: true),
            (26, 3) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.NationalPride,
                "NGÀY THÀNH LẬP ĐOÀN TNCS HỒ CHÍ MINH · 26/03",
                "Tuổi trẻ Việt Nam xung kích, sáng tạo và cống hiến",
                IsSolarHighlight: true),
            (7, 5) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.NationalPride,
                "CHIẾN THẮNG ĐIỆN BIÊN PHỦ · 07/05",
                "Lừng lẫy năm châu, chấn động địa cầu · Tự hào lịch sử Việt Nam",
                IsSolarHighlight: true),
            (19, 5) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.SolemnGratitude,
                "NGÀY SINH CHỦ TỊCH HỒ CHÍ MINH · 19/05",
                "Đời đời nhớ ơn Bác Hồ kính yêu – Vị cha già của dân tộc Việt Nam",
                IsSolarHighlight: true),
            (19, 8) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.NationalPride,
                "CÁCH MẠNG THÁNG TÁM & NGÀY TRUYỀN THỐNG CAND · 19/08",
                "Mốc son lịch sử dân tộc · Vì nước quên thân, vì dân phục vụ",
                IsSolarHighlight: true),
            (10, 10) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.NationalPride,
                "NGÀY GIẢI PHÓNG THỦ ĐÔ HÀ NỘI · 10/10",
                "Tự hào ngàn năm văn hiến · Hà Nội trái tim của cả nước",
                IsSolarHighlight: true),
            (18, 11) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.NationalPride,
                "NGÀY ĐẠI ĐOÀN KẾT TOÀN DÂN TỘC · 18/11",
                "Đoàn kết – Nghĩa tình – Chung sức xây dựng quê hương giàu đẹp",
                IsSolarHighlight: true),
            (19, 12) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.NationalPride,
                "NGÀY TOÀN QUỐC KHÁNG CHIẾN · 19/12",
                "Ký ức hào hùng về tinh thần quyết tử cho Tổ quốc quyết sinh",
                IsSolarHighlight: true),
            (22, 12) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.NationalPride,
                "NGÀY THÀNH LẬP QUÂN ĐỘI NHÂN DÂN VIỆT NAM · 22/12",
                "Tri ân Bộ đội Cụ Hồ · Vững tay súng bảo vệ bình yên Tổ quốc",
                IsSolarHighlight: true),

            // --- Solemn Gratitude & Memorial Days ---
            (27, 7) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.SolemnGratitude,
                "NGÀY THƯƠNG BINH – LIỆT SĨ · 27/07",
                "Đời đời ghi nhớ công ơn các Anh hùng Liệt sĩ và Thương bệnh binh",
                IsSolarHighlight: true),

            // --- Cultural, Education & Profession Appreciation Days ---
            (27, 2) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.CulturalHeritage,
                "NGÀY THẦY THUỐC VIỆT NAM · 27/02",
                "Tri ân đội ngũ y bác sĩ · Lương y như từ mẫu",
                IsSolarHighlight: true),
            (21, 4) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.CulturalHeritage,
                "NGÀY SÁCH & VĂN HÓA ĐỌC VIỆT NAM · 21/04",
                "Lan tỏa tri thức · Nuôi dưỡng tâm hồn qua từng trang sách",
                IsSolarHighlight: true),
            (21, 6) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.CulturalHeritage,
                "NGÀY BÁO CHÍ CÁCH MẠNG VIỆT NAM · 21/06",
                "Tri ân những người làm báo tận tâm vì sự thật và cộng đồng",
                IsSolarHighlight: true),
            (13, 10) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.CulturalHeritage,
                "NGÀY DOANH NHÂN VIỆT NAM · 13/10",
                "Chúc cộng đồng doanh nhân bản lĩnh, thịnh vượng và vươn xa",
                IsSolarHighlight: true),
            (9, 11) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.CulturalHeritage,
                "NGÀY PHÁP LUẬT VIỆT NAM · 09/11",
                "Sống và làm việc theo Hiến pháp và pháp luật",
                IsSolarHighlight: true),
            (20, 11) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.CulturalHeritage,
                "CHÚC MỪNG NGÀY NHÀ GIÁO VIỆT NAM · 20/11",
                "Tôn sư trọng đạo · Tri ân những người lái đò thầm lặng",
                IsSolarHighlight: true),
            (23, 11) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.CulturalHeritage,
                "NGÀY DI SẢN VĂN HÓA VIỆT NAM · 23/11",
                "Trân trọng, bảo tồn và phát huy di sản ngàn năm của cha ông",
                IsSolarHighlight: true),

            // --- Warm Celebration Days (Women, Family, Children) ---
            (8, 3) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.WarmCelebration,
                "CHÚC MỪNG NGÀY QUỐC TẾ PHỤ NỮ · 08/03",
                "Kính chúc một nửa thế giới luôn rạng rỡ, bình an và tràn đầy yêu thương",
                IsSolarHighlight: true),
            (1, 6) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.WarmCelebration,
                "CHÚC MỪNG NGÀY QUỐC TẾ THIẾU NHI · 01/06",
                "Chúc các em nhỏ luôn hồn nhiên, chăm ngoan và ngập tràn tiếng cười",
                IsSolarHighlight: true),
            (28, 6) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.WarmCelebration,
                "NGÀY GIA ĐÌNH VIỆT NAM · 28/06",
                "Gia đình là điểm tựa yêu thương · Chúc tổ ấm luôn bình an hạnh phúc",
                IsSolarHighlight: true),
            (20, 10) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.WarmCelebration,
                "CHÚC MỪNG NGÀY PHỤ NỮ VIỆT NAM · 20/10",
                "Tôn vinh vẻ đẹp, sự dịu dàng và bản lĩnh của phụ nữ Việt Nam",
                IsSolarHighlight: true),

            // --- Winter / Christmas ---
            (24, 12) or (25, 12) => new LunarFestivalInfo(
                LunarFestivalTier.VietnamObservance,
                FestivalMood.WinterChristmas,
                "MÙA GIÁNG SINH AN LÀNH · NOEL",
                "Chúc mùa Giáng sinh ấm áp, bình an và ngập tràn yêu thương",
                IsSolarHighlight: true),
            _ => null
        };
    }

    public static LunarFestivalInfo? GetLunarFestivalInfo(Models.LunarDate lunar)
    {
        if (lunar.IsLeapMonth)
        {
            return null;
        }

        bool isNewYearsEve = !string.IsNullOrEmpty(lunar.HolidayName) &&
                             lunar.HolidayName.Contains("Giao Thừa", StringComparison.OrdinalIgnoreCase);

        if (isNewYearsEve)
        {
            return new LunarFestivalInfo(
                LunarFestivalTier.TetNguyenDan,
                FestivalMood.TetSpring,
                "ĐÊM GIAO THỪA · TẤT NIÊN",
                "Tống cựu nghênh tân · Đón Xuân mới an khang thịnh vượng");
        }

        if (lunar.Month == 1 && lunar.Day is >= 1 and <= 5)
        {
            return lunar.Day switch
            {
                1 => new LunarFestivalInfo(
                    LunarFestivalTier.TetNguyenDan,
                    FestivalMood.TetSpring,
                    $"CHÚC MỪNG NĂM MỚI · XUÂN {lunar.YearCanChi.ToUpperInvariant()}",
                    "Vạn sự như ý · An khang thịnh vượng · Phúc lộc đầy nhà",
                    $"Mùng 1 Tết · Xuân {lunar.YearCanChi}"),
                2 => new LunarFestivalInfo(
                    LunarFestivalTier.TetNguyenDan,
                    FestivalMood.TetSpring,
                    $"MÙNG 2 TẾT · XUÂN {lunar.YearCanChi.ToUpperInvariant()}",
                    "Gia đạo bình an · Sum vầy hạnh phúc · Tài lộc dồi dào",
                    $"Mùng 2 Tết · Xuân {lunar.YearCanChi}"),
                3 => new LunarFestivalInfo(
                    LunarFestivalTier.TetNguyenDan,
                    FestivalMood.TetSpring,
                    $"MÙNG 3 TẾT · XUÂN {lunar.YearCanChi.ToUpperInvariant()}",
                    "Tôn sư trọng đạo · Tấn tài tấn lộc · Xuân mới hanh thông",
                    $"Mùng 3 Tết · Xuân {lunar.YearCanChi}"),
                4 => new LunarFestivalInfo(
                    LunarFestivalTier.TetNguyenDan,
                    FestivalMood.TetSpring,
                    $"MÙNG 4 TẾT · DU XUÂN {lunar.YearCanChi.ToUpperInvariant()}",
                    "Khai xuân rực rỡ · Vạn điều may mắn · Bình an cát tường",
                    $"Mùng 4 Tết · Xuân {lunar.YearCanChi}"),
                _ => new LunarFestivalInfo(
                    LunarFestivalTier.TetNguyenDan,
                    FestivalMood.TetSpring,
                    $"MÙNG 5 TẾT · KHAI XUÂN {lunar.YearCanChi.ToUpperInvariant()}",
                    "Khởi đầu thuận lợi · Công danh rạng rỡ · Mã đáo thành công",
                    $"Mùng 5 Tết · Xuân {lunar.YearCanChi}")
            };
        }

        return (lunar.Day, lunar.Month) switch
        {
            (23, 12) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.TetSpring,
                "TẾT ÔNG CÔNG ÔNG TÁO",
                "Tiễn Táo Quân chầu trời · Sắm sửa đón Tết cổ truyền"),
            (15, 1) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.MoonlightLantern,
                "TẾT NGUYÊN TIÊU · RẰM THÁNG GIÊNG",
                "Cầu bình an cát tường · Cả năm thuận hòa viên mãn"),
            (3, 3) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.SolemnGratitude,
                "TẾT HÀN THỰC",
                "Bánh trôi bánh chay · Tưởng nhớ tổ tiên nguồn cội"),
            (10, 3) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.SolemnGratitude,
                "GIỖ TỔ HÙNG VƯƠNG · QUỐC LỄ",
                "Dù ai đi ngược về xuôi · Nhớ ngày Giỗ Tổ mồng Mười tháng Ba"),
            (15, 4) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.SolemnGratitude,
                "ĐẠI LỄ PHẬT ĐẢN",
                "Tâm an trí sáng · Từ bi hỷ xả · Cuộc sống bình yên"),
            (5, 5) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.CulturalHeritage,
                "TẾT ĐOAN NGỌ",
                "Tết diệt sâu bọ · Mùa màng bội thu · Sức khỏe dồi dào"),
            (15, 7) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.SolemnGratitude,
                "LỄ VU LAN BÁO HIẾU",
                "Công cha nghĩa mẹ · Bông hồng cài áo · Hiếu đạo vẹn tròn"),
            (15, 8) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.MoonlightLantern,
                "TẾT TRUNG THU · ĐÊM HỘI TRĂNG RẰM",
                "Trăng rằm đoàn viên · Ấm áp sum vầy bên gia đình"),
            (10, 10) => new LunarFestivalInfo(
                LunarFestivalTier.TraditionalTet,
                FestivalMood.CulturalHeritage,
                "TẾT CƠM MỚI · TRÙNG THẬP",
                "Mừng mùa gặt mới · Ấm no sung túc · An lành"),
            _ => null
        };
    }
}
