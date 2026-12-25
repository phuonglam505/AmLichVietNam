/* ==========================================================================
   Âm Lịch Việt Nam — Interactive Showcase & Astronomical Lunar Engine (UTC+7)
   ========================================================================== */

(() => {
  "use strict";

  // ------------------------------------------------------------------------
  // 1. Vietnamese Astronomical Lunar Calendar Engine (Ho Ngoc Duc / UTC+7)
  // ------------------------------------------------------------------------
  const PI = Math.PI;
  const TZ = 7;

  const CAN = ["Giáp", "Ất", "Bính", "Đinh", "Mậu", "Kỷ", "Canh", "Tân", "Nhâm", "Quý"];
  const CHI = ["Tý", "Sửu", "Dần", "Mão", "Thìn", "Tỵ", "Ngọ", "Mùi", "Thân", "Dậu", "Tuất", "Hợi"];
  const WEEKDAYS = ["Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy"];
  const HOUR_RANGES = [
    "Tý (23-1h)", "Sửu (1-3h)", "Dần (3-5h)", "Mão (5-7h)",
    "Thìn (7-9h)", "Tỵ (9-11h)", "Ngọ (11-13h)", "Mùi (13-15h)",
    "Thân (15-17h)", "Dậu (17-19h)", "Tuất (19-21h)", "Hợi (21-23h)"
  ];
  // Lucky hours lookup by day Chi index (0=Tý .. 11=Hợi)
  const LUCKY_HOURS_BY_CHI = [
    [0, 1, 3, 6, 8, 9],   // Tý, Ngọ
    [2, 3, 5, 8, 10, 11], // Sửu, Mùi
    [0, 1, 4, 5, 7, 10],  // Dần, Thân
    [0, 2, 3, 6, 7, 9],   // Mão, Dậu
    [2, 4, 5, 8, 9, 11],  // Thìn, Tuất
    [1, 4, 6, 7, 10, 11]  // Tỵ, Hợi
  ];

  function INT(d) {
    return Math.floor(d);
  }

  function jdFromDate(dd, mm, yy) {
    const a = INT((14 - mm) / 12);
    const y = yy + 4800 - a;
    const m = mm + 12 * a - 3;
    let jd = dd + INT((153 * m + 2) / 5) + 365 * y + INT(y / 4) - INT(y / 100) + INT(y / 400) - 32045;
    if (jd < 2299161) {
      jd = dd + INT((153 * m + 2) / 5) + 365 * y + INT(y / 4) - 32083;
    }
    return jd;
  }

  function jdToDate(jd) {
    let a, b, c;
    if (jd > 2299160) {
      a = jd + 32044;
      b = INT((4 * a + 3) / 146097);
      c = a - INT((b * 146097) / 4);
    } else {
      b = 0;
      c = jd + 32082;
    }
    const d = INT((4 * c + 3) / 1461);
    const e = c - INT((1461 * d) / 4);
    const m = INT((5 * e + 2) / 153);
    const day = e - INT((153 * m + 2) / 5) + 1;
    const month = m + 3 - 12 * INT(m / 10);
    const year = b * 100 + d - 4800 + INT(m / 10);
    return { day, month, year };
  }

  function newMoon(k) {
    const T = k / 1236.85;
    const T2 = T * T;
    const T3 = T2 * T;
    const dr = PI / 180;
    let Jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * T2 - 0.000000155 * T3;
    Jd1 += 0.00033 * Math.sin((166.56 + 132.87 * T - 0.009173 * T2) * dr);
    const M = 359.2242 + 29.10535608 * k - 0.0000333 * T2 - 0.00000347 * T3;
    const Mpr = 306.0253 + 385.81691806 * k + 0.0107306 * T2 + 0.00001236 * T3;
    const F = 21.2964 + 390.67050646 * k - 0.0016528 * T2 - 0.00000239 * T3;
    let C1 = (0.1734 - 0.000393 * T) * Math.sin(M * dr) + 0.0021 * Math.sin(2 * dr * M);
    C1 -= 0.4068 * Math.sin(Mpr * dr) + 0.0161 * Math.sin(dr * 2 * Mpr);
    C1 -= 0.0004 * Math.sin(dr * 3 * Mpr);
    C1 += 0.0104 * Math.sin(dr * 2 * F) - 0.0051 * Math.sin(dr * (M + Mpr));
    C1 -= 0.0074 * Math.sin(dr * (M - Mpr)) + 0.0004 * Math.sin(dr * (2 * F + M));
    C1 -= 0.0004 * Math.sin(dr * (2 * F - M)) - 0.0006 * Math.sin(dr * (2 * F + Mpr));
    C1 += 0.001 * Math.sin(dr * (2 * F - Mpr)) + 0.0005 * Math.sin(dr * (2 * Mpr + M));
    let deltat;
    if (T < -11) {
      deltat = 0.001 + 0.000839 * T + 0.0002261 * T2 - 0.00000845 * T3 - 0.000000081 * T * T3;
    } else {
      deltat = -0.000278 + 0.000265 * T + 0.000262 * T2;
    }
    return Jd1 + C1 - deltat;
  }

  function getNewMoonDay(k, timeZone) {
    return INT(newMoon(k) + 0.5 + timeZone / 24);
  }

  function sunLongitude(jdn) {
    const T = (jdn - 2451545.0) / 36525;
    const T2 = T * T;
    const dr = PI / 180;
    const M = 357.5291 + 35999.0503 * T - 0.0001559 * T2 - 0.00000048 * T * T2;
    const L0 = 280.46645 + 36000.76983 * T + 0.0003032 * T2;
    let DL = (1.9146 - 0.004817 * T - 0.000014 * T2) * Math.sin(dr * M);
    DL += (0.019993 - 0.000101 * T) * Math.sin(dr * 2 * M) + 0.00029 * Math.sin(dr * 3 * M);
    let L = (L0 + DL) * dr;
    L -= PI * 2 * INT(L / (PI * 2));
    return L;
  }

  function getSunLongitude(dayNumber, timeZone) {
    return INT((sunLongitude(dayNumber - 0.5 - timeZone / 24) / PI) * 6);
  }

  function getLunarMonth11(yy, timeZone) {
    const off = jdFromDate(31, 12, yy) - 2415021;
    const k = INT(off / 29.530588853);
    let nm = getNewMoonDay(k, timeZone);
    const sunLong = getSunLongitude(nm, timeZone);
    if (sunLong >= 9) {
      nm = getNewMoonDay(k - 1, timeZone);
    }
    return nm;
  }

  function getLeapMonthOffset(a11, timeZone) {
    const k = INT((a11 - 2415021.076998695) / 29.530588853 + 0.5);
    let last = 0;
    let i = 1;
    let arc = getSunLongitude(getNewMoonDay(k + i, timeZone), timeZone);
    do {
      last = arc;
      i++;
      arc = getSunLongitude(getNewMoonDay(k + i, timeZone), timeZone);
    } while (arc !== last && i < 14);
    return i - 1;
  }

  function solarToLunar(dd, mm, yy, timeZone = TZ) {
    const dayNumber = jdFromDate(dd, mm, yy);
    const k = INT((dayNumber - 2415021.076998695) / 29.530588853);
    let monthStart = getNewMoonDay(k + 1, timeZone);
    if (monthStart > dayNumber) {
      monthStart = getNewMoonDay(k, timeZone);
    }
    let a11 = getLunarMonth11(yy, timeZone);
    let b11 = a11;
    let lunarYear;
    if (a11 >= monthStart) {
      lunarYear = yy;
      a11 = getLunarMonth11(yy - 1, timeZone);
    } else {
      lunarYear = yy + 1;
      b11 = getLunarMonth11(yy + 1, timeZone);
    }
    const lunarDay = dayNumber - monthStart + 1;
    const diff = INT((monthStart - a11) / 29);
    let lunarLeap = false;
    let lunarMonth = diff + 11;
    if (b11 - a11 > 365) {
      const leapMonthDiff = getLeapMonthOffset(a11, timeZone);
      if (diff >= leapMonthDiff) {
        lunarMonth = diff + 10;
        if (diff === leapMonthDiff) {
          lunarLeap = true;
        }
      }
    }
    if (lunarMonth > 12) lunarMonth -= 12;
    if (lunarMonth >= 11 && diff < 4) lunarYear -= 1;

    return {
      day: lunarDay,
      month: lunarMonth,
      year: lunarYear,
      leap: lunarLeap,
      jd: dayNumber
    };
  }

  function lunarToSolar(lunarDay, lunarMonth, lunarYear, lunarLeap = false, timeZone = TZ) {
    let a11, b11;
    if (lunarMonth < 11) {
      a11 = getLunarMonth11(lunarYear - 1, timeZone);
      b11 = getLunarMonth11(lunarYear, timeZone);
    } else {
      a11 = getLunarMonth11(lunarYear, timeZone);
      b11 = getLunarMonth11(lunarYear + 1, timeZone);
    }
    const k = INT(0.5 + (a11 - 2415021.076998695) / 29.530588853);
    let off = lunarMonth - 11;
    if (off < 0) off += 12;
    if (b11 - a11 > 365) {
      const leapOff = getLeapMonthOffset(a11, timeZone);
      let leapMonth = leapOff - 2;
      if (leapMonth < 0) leapMonth += 12;
      if (lunarLeap && lunarMonth !== leapMonth) {
        return null;
      } else if (lunarLeap || off >= leapOff) {
        off += 1;
      }
    } else if (lunarLeap) {
      return null;
    }
    const monthStart = getNewMoonDay(k + off, timeZone);
    const nextMonthStart = getNewMoonDay(k + off + 1, timeZone);
    const monthLen = nextMonthStart - monthStart;
    if (lunarDay < 1 || lunarDay > monthLen) {
      return null;
    }
    const jd = monthStart + lunarDay - 1;
    return { ...jdToDate(jd), jd };
  }

  function getYearCanChi(year) {
    return `${CAN[(year + 6) % 10]} ${CHI[(year + 8) % 12]}`;
  }

  function getMonthCanChi(lunarMonth, lunarYear) {
    const canIdx = (lunarYear * 12 + lunarMonth + 3) % 10;
    const chiIdx = (lunarMonth + 1) % 12;
    return `${CAN[canIdx]} ${CHI[chiIdx]}`;
  }

  function getDayCanChi(jd) {
    return {
      text: `${CAN[(jd + 9) % 10]} ${CHI[(jd + 1) % 12]}`,
      chiIdx: (jd + 1) % 12
    };
  }

  function getLuckyHoursText(chiIdx) {
    const indices = LUCKY_HOURS_BY_CHI[chiIdx % 6];
    return indices.map((i) => HOUR_RANGES[i]).join(", ");
  }

  function getHolidayName(solarDay, solarMonth, lunarDay, lunarMonth, lunarLeap) {
    const list = [];
    if (!lunarLeap) {
      if (lunarMonth === 1 && lunarDay === 1) list.push("Mùng 1 Tết Nguyên Đán");
      else if (lunarMonth === 1 && lunarDay === 2) list.push("Mùng 2 Tết Nguyên Đán");
      else if (lunarMonth === 1 && lunarDay === 3) list.push("Mùng 3 Tết Nguyên Đán");
      else if (lunarMonth === 1 && lunarDay === 15) list.push("Tết Nguyên Tiêu (Rằm tháng Giêng)");
      else if (lunarMonth === 3 && lunarDay === 10) list.push("Giỗ Tổ Hùng Vương");
      else if (lunarMonth === 4 && lunarDay === 15) list.push("Lễ Phật Đản");
      else if (lunarMonth === 5 && lunarDay === 5) list.push("Tết Đoan Ngọ");
      else if (lunarMonth === 7 && lunarDay === 15) list.push("Lễ Vu Lan (Rằm tháng 7)");
      else if (lunarMonth === 8 && lunarDay === 15) list.push("Tết Trung Thu");
      else if (lunarMonth === 12 && lunarDay === 23) list.push("Ông Công Ông Táo");
    }
    if (solarMonth === 1 && solarDay === 1) list.push("Tết Dương lịch");
    if (solarMonth === 4 && solarDay === 30) list.push("Ngày Giải phóng miền Nam 30/4");
    if (solarMonth === 5 && solarDay === 1) list.push("Quốc tế Lao động 1/5");
    if (solarMonth === 7 && solarDay === 27) list.push("Ngày Thương binh – Liệt sĩ 27/7");
    if (solarMonth === 9 && solarDay === 2) list.push("Quốc khánh nước CHXHCN Việt Nam 2/9");
    if (solarMonth === 11 && solarDay === 20) list.push("Ngày Nhà giáo Việt Nam 20/11");
    if (solarMonth === 11 && solarDay === 24) list.push("Ngày Văn hóa Việt Nam 24/11");
    if (solarMonth === 12 && solarDay === 25) list.push("Lễ Giáng Sinh");
    return list.join(" · ");
  }

  function pad2(n) {
    return String(n).padStart(2, "0");
  }

  // ------------------------------------------------------------------------
  // 2. Render Today Live Card & Countdowns
  // ------------------------------------------------------------------------
  function updateTodayWidget() {
    const now = new Date();
    const dd = now.getDate();
    const mm = now.getMonth() + 1;
    const yy = now.getFullYear();

    const lunar = solarToLunar(dd, mm, yy);
    const dayCC = getDayCanChi(lunar.jd);
    const monthCC = getMonthCanChi(lunar.month, lunar.year);
    const yearCC = getYearCanChi(lunar.year);
    const weekday = WEEKDAYS[now.getDay()];

    document.getElementById("todayWeekday").textContent = weekday;
    document.getElementById("todaySolarDay").textContent = pad2(dd);
    document.getElementById("todaySolarMY").textContent = `Tháng ${mm} năm ${yy}`;
    document.getElementById("todayLunarDay").textContent = pad2(lunar.day);
    document.getElementById("todayLunarMY").textContent =
      `Tháng ${lunar.month}${lunar.leap ? " (Nhuận)" : ""} năm ${yearCC}`;
    document.getElementById("todayCanChi").textContent =
      `Ngày ${dayCC.text} · Tháng ${monthCC} · Năm ${yearCC}`;
    document.getElementById("todayLuckyHours").textContent = getLuckyHoursText(dayCC.chiIdx);

    const holiday = getHolidayName(dd, mm, lunar.day, lunar.month, lunar.leap);
    const hRow = document.getElementById("todayHolidayRow");
    if (holiday) {
      hRow.hidden = false;
      document.getElementById("todayHoliday").textContent = holiday;
    } else {
      hRow.hidden = true;
    }

    // Countdown to next Tết Nguyên Đán
    let nextTetYear = lunar.year;
    let tetSolar = lunarToSolar(1, 1, nextTetYear, false);
    if (!tetSolar || tetSolar.jd < lunar.jd) {
      nextTetYear = lunar.year + 1;
      tetSolar = lunarToSolar(1, 1, nextTetYear, false);
    }
    if (tetSolar) {
      const diffTet = tetSolar.jd - lunar.jd;
      document.getElementById("tetLabel").textContent = `Tết ${getYearCanChi(nextTetYear)}`;
      document.getElementById("tetCountdown").textContent = diffTet === 0 ? "Hôm nay!" : `Còn ${diffTet} ngày`;
      document.getElementById("tetDateNote").textContent =
        `Dương lịch: ${pad2(tetSolar.day)}/${pad2(tetSolar.month)}/${tetSolar.year}`;
    }

    // Countdown to next Rằm (15th lunar day)
    let ramSolar = null;
    for (let offset = 0; offset <= 35; offset++) {
      const s = jdToDate(lunar.jd + offset);
      const l = solarToLunar(s.day, s.month, s.year);
      if (l.day === 15) {
        ramSolar = { ...s, lunarMonth: l.month, leap: l.leap, diff: offset };
        break;
      }
    }
    if (ramSolar) {
      document.getElementById("ramCountdown").textContent =
        ramSolar.diff === 0 ? "Hôm nay!" : `Còn ${ramSolar.diff} ngày`;
      document.getElementById("ramDateNote").textContent =
        `15/${ramSolar.lunarMonth}${ramSolar.leap ? "N" : ""} ÂL · ${pad2(ramSolar.day)}/${pad2(ramSolar.month)}/${ramSolar.year}`;
    }
  }

  function updateClock() {
    const now = new Date();
    document.getElementById("todayClock").textContent =
      `${pad2(now.getHours())}:${pad2(now.getMinutes())}:${pad2(now.getSeconds())}`;
  }

  updateTodayWidget();
  updateClock();
  setInterval(updateClock, 1000);

  // ------------------------------------------------------------------------
  // 3. Interactive Solar <-> Lunar Converter
  // ------------------------------------------------------------------------
  const solarInput = document.getElementById("solarInput");
  const lunarDayIn = document.getElementById("lunarDayIn");
  const lunarMonthIn = document.getElementById("lunarMonthIn");
  const lunarYearIn = document.getElementById("lunarYearIn");
  const lunarLeapIn = document.getElementById("lunarLeapIn");
  const formS2L = document.getElementById("formS2L");
  const formL2S = document.getElementById("formL2S");
  const convKicker = document.getElementById("convKicker");
  const convMain = document.getElementById("convMain");
  const convSub = document.getElementById("convSub");
  const convExtra = document.getElementById("convExtra");

  let convMode = "s2l";

  function setSolarInputToToday() {
    const now = new Date();
    solarInput.value = `${now.getFullYear()}-${pad2(now.getMonth() + 1)}-${pad2(now.getDate())}`;
  }

  function renderS2L() {
    if (!solarInput.value) return;
    const [yy, mm, dd] = solarInput.value.split("-").map(Number);
    if (!yy || !mm || !dd) return;
    const lunar = solarToLunar(dd, mm, yy);
    const dayCC = getDayCanChi(lunar.jd);
    const monthCC = getMonthCanChi(lunar.month, lunar.year);
    const yearCC = getYearCanChi(lunar.year);
    const weekday = WEEKDAYS[new Date(yy, mm - 1, dd).getDay()];
    const holiday = getHolidayName(dd, mm, lunar.day, lunar.month, lunar.leap);

    convKicker.textContent = `${weekday}, ${pad2(dd)}/${pad2(mm)}/${yy} (Dương lịch) → Âm lịch`;
    convMain.textContent = `Ngày ${lunar.day} tháng ${lunar.month}${lunar.leap ? " (Nhuận)" : ""} năm ${yearCC}`;
    convSub.textContent = `Ngày ${dayCC.text} · Tháng ${monthCC} · Năm ${yearCC} (${lunar.year})`;
    convExtra.textContent = holiday
      ? `★ ${holiday} · Giờ Hoàng đạo: ${getLuckyHoursText(dayCC.chiIdx)}`
      : `Giờ Hoàng đạo: ${getLuckyHoursText(dayCC.chiIdx)}`;
  }

  function renderL2S() {
    const d = Number(lunarDayIn.value);
    const m = Number(lunarMonthIn.value);
    const y = Number(lunarYearIn.value);
    const leap = lunarLeapIn.checked;

    if (!d || !m || !y || y < 1900 || y > 2100) {
      convKicker.textContent = "Lưu ý nhập liệu";
      convMain.textContent = "Vui lòng nhập năm từ 1900 đến 2100";
      convSub.textContent = "";
      convExtra.textContent = "";
      return;
    }

    const solar = lunarToSolar(d, m, y, leap);
    if (!solar) {
      convKicker.textContent = "Không tồn tại ngày Âm lịch này";
      convMain.textContent = leap
        ? `Năm ${y} (${getYearCanChi(y)}) không có tháng ${m} nhuận`
        : `Tháng ${m}/${y} Âm lịch chỉ có 29 ngày`;
      convSub.textContent = "Hãy bỏ chọn tháng nhuận hoặc điều chỉnh ngày từ 1 – 29.";
      convExtra.textContent = "";
      return;
    }

    const dayCC = getDayCanChi(solar.jd);
    const monthCC = getMonthCanChi(m, y);
    const yearCC = getYearCanChi(y);
    const weekday = WEEKDAYS[new Date(solar.year, solar.month - 1, solar.day).getDay()];
    const holiday = getHolidayName(solar.day, solar.month, d, m, leap);

    convKicker.textContent = `Ngày ${d}/${m}${leap ? " (Nhuận)" : ""}/${y} Âm lịch → Dương lịch`;
    convMain.textContent = `${weekday}, ${pad2(solar.day)}/${pad2(solar.month)}/${solar.year}`;
    convSub.textContent = `Ngày ${dayCC.text} · Tháng ${monthCC} · Năm ${yearCC}`;
    convExtra.textContent = holiday
      ? `★ ${holiday} · Giờ Hoàng đạo: ${getLuckyHoursText(dayCC.chiIdx)}`
      : `Giờ Hoàng đạo: ${getLuckyHoursText(dayCC.chiIdx)}`;
  }

  setSolarInputToToday();
  renderS2L();

  solarInput.addEventListener("input", renderS2L);
  [lunarDayIn, lunarMonthIn, lunarYearIn, lunarLeapIn].forEach((el) =>
    el.addEventListener("input", renderL2S)
  );

  document.getElementById("btnResetToday").addEventListener("click", () => {
    setSolarInputToToday();
    renderS2L();
  });

  function switchConvMode(mode) {
    convMode = mode;
    document.querySelectorAll(".conv-tab").forEach((btn) => {
      const active = btn.dataset.mode === mode;
      btn.classList.toggle("active", active);
      btn.setAttribute("aria-selected", String(active));
    });
    formS2L.hidden = mode !== "s2l";
    formL2S.hidden = mode !== "l2s";
    if (mode === "s2l") renderS2L();
    else renderL2S();
  }

  document.querySelectorAll(".conv-tab").forEach((btn) => {
    btn.addEventListener("click", () => switchConvMode(btn.dataset.mode));
  });

  // Quick lookup chips
  document.querySelectorAll(".chip-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
      const nowYear = new Date().getFullYear();
      const targetYear = btn.dataset.quick === "tet2027" ? 2027 : nowYear;
      switchConvMode("l2s");
      lunarLeapIn.checked = false;
      if (btn.dataset.quick === "tet2027") {
        lunarDayIn.value = 1;
        lunarMonthIn.value = 1;
        lunarYearIn.value = 2027;
      } else if (btn.dataset.quick === "hungvuong") {
        lunarDayIn.value = 10;
        lunarMonthIn.value = 3;
        lunarYearIn.value = targetYear;
      } else if (btn.dataset.quick === "trungthu") {
        lunarDayIn.value = 15;
        lunarMonthIn.value = 8;
        lunarYearIn.value = targetYear;
      }
      renderL2S();
    });
  });

  // ------------------------------------------------------------------------
  // 4. Interactive Hero 4-Shape Stage Switcher
  // ------------------------------------------------------------------------
  const SHAPES = {
    circle: {
      img: "assets/widget-circle.png",
      banner: "assets/banner-02-circle.png",
      title: "Hình Tròn · Đồng Hồ Kim La Mã",
      desc: "Kim giờ & phút cập nhật từng phút ẩn mờ sau mặt lịch, kèm nhắc việc và thời tiết tinh tế."
    },
    full: {
      img: "assets/widget-full.png",
      banner: "assets/banner-01-full.png",
      title: "Chữ Nhật Đứng · Lịch Vạn Niên Đầy Đủ",
      desc: "Hiển thị trọn vẹn Dương – Âm, Giờ Hoàng đạo, thời tiết 5 ngày, lịch tháng mở rộng & nhắc việc."
    },
    wide: {
      img: "assets/widget-wide.png",
      banner: "assets/banner-03-wide.png",
      title: "Bố Cục Ngang 2 Cột · Màn Hình Rộng",
      desc: "Cân đối tinh gọn cho màn hình Widescreen, nổi bật trên bộ 30 ảnh nền di sản Việt Nam."
    },
    octagon: {
      img: "assets/widget-octagon.png",
      banner: "assets/banner-04-octagon.png",
      title: "Hình Bát Giác · Chế Độ Hoàng Đạo",
      desc: "Khung vát 8 cạnh cổ điển hiển thị nhanh Mệnh ngày, Giờ Hoàng đạo, Tuổi xung & nhắc việc."
    }
  };

  let currentShape = "circle";
  const stageImage = document.getElementById("stageImage");
  const stageTitle = document.getElementById("stageTitle");
  const stageDesc = document.getElementById("stageDesc");

  function setShape(key) {
    if (!SHAPES[key] || key === currentShape) return;
    currentShape = key;
    const item = SHAPES[key];

    document.querySelectorAll(".stage-tab").forEach((tab) => {
      const active = tab.dataset.shape === key;
      tab.classList.toggle("active", active);
      tab.setAttribute("aria-selected", String(active));
    });

    stageImage.classList.add("switching");
    setTimeout(() => {
      stageImage.src = item.img;
      stageImage.alt = `Âm Lịch Việt Nam — ${item.title}`;
      stageTitle.textContent = item.title;
      stageDesc.textContent = item.desc;
      stageImage.classList.remove("switching");
    }, 150);
  }

  document.querySelectorAll(".stage-tab").forEach((tab) => {
    tab.addEventListener("click", () => setShape(tab.dataset.shape));
  });

  // ------------------------------------------------------------------------
  // 5. Lightbox Viewer
  // ------------------------------------------------------------------------
  const lightbox = document.getElementById("lightbox");
  const lightboxImg = document.getElementById("lightboxImg");
  const lightboxCaption = document.getElementById("lightboxCaption");

  function openLightbox(src, caption) {
    lightboxImg.src = src;
    lightboxImg.alt = caption;
    lightboxCaption.textContent = caption;
    lightbox.hidden = false;
    document.body.style.overflow = "hidden";
  }

  function closeLightbox() {
    lightbox.hidden = true;
    document.body.style.overflow = "";
  }

  document.getElementById("stageZoomBtn").addEventListener("click", () => {
    const item = SHAPES[currentShape];
    openLightbox(item.banner, `${item.title} — ${item.desc}`);
  });
  stageImage.addEventListener("click", () => {
    const item = SHAPES[currentShape];
    openLightbox(item.banner, `${item.title} — ${item.desc}`);
  });

  document.querySelectorAll(".gallery-item").forEach((fig) => {
    fig.addEventListener("click", () => {
      openLightbox(fig.dataset.lightbox, fig.dataset.caption || "");
    });
  });

  document.getElementById("lightboxClose").addEventListener("click", closeLightbox);
  lightbox.addEventListener("click", (e) => {
    if (e.target === lightbox) closeLightbox();
  });
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && !lightbox.hidden) closeLightbox();
  });

  // ------------------------------------------------------------------------
  // 6. OS Download Tabs & Clipboard Copy
  // ------------------------------------------------------------------------
  function selectOS(os) {
    document.querySelectorAll(".os-tab").forEach((tab) => {
      const active = tab.dataset.os === os;
      tab.classList.toggle("active", active);
      tab.setAttribute("aria-selected", String(active));
    });
    document.getElementById("panel-windows").hidden = os !== "windows";
    document.getElementById("panel-ubuntu").hidden = os !== "ubuntu";
  }

  document.querySelectorAll(".os-tab").forEach((tab) => {
    tab.addEventListener("click", () => selectOS(tab.dataset.os));
  });

  document.querySelectorAll("[data-select-os]").forEach((el) => {
    el.addEventListener("click", () => selectOS(el.dataset.selectOs));
  });

  // Auto-select Linux tab for Linux visitors
  if (/Linux/i.test(navigator.userAgent) && !/Android/i.test(navigator.userAgent)) {
    selectOS("ubuntu");
  }

  document.querySelectorAll(".copy-btn").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const target = document.getElementById(btn.dataset.copyTarget);
      if (!target) return;
      try {
        await navigator.clipboard.writeText(target.textContent.trim());
        btn.textContent = "Đã sao chép ✓";
        btn.classList.add("copied");
        setTimeout(() => {
          btn.textContent = "Sao chép";
          btn.classList.remove("copied");
        }, 1800);
      } catch {
        btn.textContent = "Chọn & Ctrl+C";
      }
    });
  });

  // ------------------------------------------------------------------------
  // 7. Mobile Menu & Scroll Reveal
  // ------------------------------------------------------------------------
  const menuToggle = document.getElementById("menuToggle");
  const mobileMenu = document.getElementById("mobileMenu");

  menuToggle.addEventListener("click", () => {
    const isOpen = !mobileMenu.hidden;
    mobileMenu.hidden = isOpen;
    menuToggle.setAttribute("aria-expanded", String(!isOpen));
  });

  mobileMenu.querySelectorAll("a").forEach((a) => {
    a.addEventListener("click", () => {
      mobileMenu.hidden = true;
      menuToggle.setAttribute("aria-expanded", "false");
    });
  });

  const revealEls = document.querySelectorAll(".reveal");
  if ("IntersectionObserver" in window) {
    const io = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add("is-visible");
            io.unobserve(entry.target);
          }
        });
      },
      { threshold: 0.02, rootMargin: "0px 0px 80px 0px" }
    );
    revealEls.forEach((el) => io.observe(el));
  } else {
    revealEls.forEach((el) => el.classList.add("is-visible"));
  }

  // ------------------------------------------------------------------------
  // 8. Interactive Lightweight Festive Canvas Preview
  // ------------------------------------------------------------------------
  const canvas = document.getElementById("festiveCanvas");
  const ctx = canvas.getContext("2d");
  const festiveStatus = document.getElementById("festiveStatus");
  const toggleFestiveBtn = document.getElementById("toggleFestiveBtn");

  const EFFECT_LABELS = {
    tet: "Tết Nguyên Đán (Pháo hoa & Hoa Mai/Đào)",
    national: "Đại Lễ 30/4 & 2/9 (Pháo hoa rực rỡ)",
    midautumn: "Rằm Trung Thu (Đèn lồng bay)",
    christmas: "Giáng Sinh (Tuyết rơi đa tầng)"
  };

  let currentEffect = "tet";
  let festiveRunning = !window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  let particles = [];
  let sparks = [];
  let cw = 0;
  let ch = 0;
  let frameTick = 0;

  function resizeCanvas() {
    const rect = canvas.parentElement.getBoundingClientRect();
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    cw = rect.width;
    ch = rect.height;
    canvas.width = Math.floor(cw * dpr);
    canvas.height = Math.floor(ch * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }

  function initParticles() {
    particles = [];
    sparks = [];
    const count = currentEffect === "midautumn" ? 18 : 34;
    for (let i = 0; i < count; i++) {
      particles.push(createParticle(true));
    }
  }

  function createParticle(randomY = false) {
    if (currentEffect === "midautumn") {
      return {
        x: Math.random() * cw,
        y: randomY ? Math.random() * ch : ch + 20,
        r: 7 + Math.random() * 8,
        vy: -(0.35 + Math.random() * 0.55),
        vx: (Math.random() - 0.5) * 0.3,
        phase: Math.random() * PI * 2
      };
    }
    if (currentEffect === "christmas") {
      return {
        x: Math.random() * cw,
        y: randomY ? Math.random() * ch : -10,
        r: 1.5 + Math.random() * 3.2,
        vy: 0.45 + Math.random() * 0.9,
        vx: (Math.random() - 0.5) * 0.4,
        alpha: 0.35 + Math.random() * 0.55
      };
    }
    // Blossom petals for Tết / ambient gold dust for National Day
    return {
      x: Math.random() * cw,
      y: randomY ? Math.random() * ch : -12,
      r: 3 + Math.random() * 3.5,
      vy: 0.5 + Math.random() * 0.75,
      vx: (Math.random() - 0.5) * 0.6,
      rot: Math.random() * PI * 2,
      vrot: (Math.random() - 0.5) * 0.04,
      color: currentEffect === "tet"
        ? (Math.random() > 0.45 ? "#facc15" : "#fb7185")
        : "#f6dc8d"
    };
  }

  function spawnFirework() {
    const cx = cw * (0.18 + Math.random() * 0.64);
    const cy = ch * (0.14 + Math.random() * 0.42);
    const palette = currentEffect === "tet"
      ? ["#fde047", "#f97316", "#fb7185", "#facc15"]
      : ["#ef4444", "#facc15", "#38bdf8", "#f97316"];
    const color = palette[Math.floor(Math.random() * palette.length)];
    for (let i = 0; i < 24; i++) {
      const ang = (PI * 2 * i) / 24 + Math.random() * 0.2;
      const spd = 1.1 + Math.random() * 2.4;
      sparks.push({
        x: cx,
        y: cy,
        vx: Math.cos(ang) * spd,
        vy: Math.sin(ang) * spd,
        life: 1,
        decay: 0.014 + Math.random() * 0.012,
        color
      });
    }
  }

  function drawFestiveFrame() {
    if (!festiveRunning) return;
    ctx.clearRect(0, 0, cw, ch);
    frameTick++;

    if ((currentEffect === "tet" || currentEffect === "national") && frameTick % 55 === 0) {
      spawnFirework();
    }

    // Draw firework sparks
    for (let i = sparks.length - 1; i >= 0; i--) {
      const s = sparks[i];
      s.x += s.vx;
      s.y += s.vy;
      s.vy += 0.03;
      s.life -= s.decay;
      if (s.life <= 0) {
        sparks.splice(i, 1);
        continue;
      }
      ctx.globalAlpha = s.life * 0.75;
      ctx.fillStyle = s.color;
      ctx.beginPath();
      ctx.arc(s.x, s.y, 2.2, 0, PI * 2);
      ctx.fill();
    }

    // Draw floating particles
    particles.forEach((p, idx) => {
      p.x += p.vx;
      p.y += p.vy;

      if (currentEffect === "midautumn") {
        p.x += Math.sin(frameTick * 0.02 + p.phase) * 0.25;
        ctx.globalAlpha = 0.55;
        const grad = ctx.createRadialGradient(p.x, p.y, 1, p.x, p.y, p.r * 1.6);
        grad.addColorStop(0, "#fde68a");
        grad.addColorStop(0.55, "#f59e0b");
        grad.addColorStop(1, "rgba(245, 158, 11, 0)");
        ctx.fillStyle = grad;
        ctx.beginPath();
        ctx.ellipse(p.x, p.y, p.r, p.r * 1.25, 0, 0, PI * 2);
        ctx.fill();
        if (p.y < -25) particles[idx] = createParticle(false);
      } else if (currentEffect === "christmas") {
        ctx.globalAlpha = p.alpha;
        ctx.fillStyle = "#f8fafc";
        ctx.beginPath();
        ctx.arc(p.x, p.y, p.r, 0, PI * 2);
        ctx.fill();
        if (p.y > ch + 12) particles[idx] = createParticle(false);
      } else {
        p.rot += p.vrot;
        ctx.save();
        ctx.translate(p.x, p.y);
        ctx.rotate(p.rot);
        ctx.globalAlpha = 0.5;
        ctx.fillStyle = p.color;
        ctx.beginPath();
        ctx.ellipse(0, 0, p.r, p.r * 0.55, 0, 0, PI * 2);
        ctx.fill();
        ctx.restore();
        if (p.y > ch + 15) particles[idx] = createParticle(false);
      }
    });

    ctx.globalAlpha = 1;
    requestAnimationFrame(drawFestiveFrame);
  }

  function setEffect(eff) {
    currentEffect = eff;
    document.querySelectorAll(".festive-card").forEach((c) => {
      c.classList.toggle("active", c.dataset.effect === eff);
    });
    festiveStatus.innerHTML = `Đang mô phỏng nhẹ: <strong>${EFFECT_LABELS[eff]}</strong>`;
    initParticles();
    if (eff === "tet" || eff === "national") spawnFirework();
    if (!festiveRunning) {
      festiveRunning = true;
      toggleFestiveBtn.textContent = "Tạm dừng hiệu ứng";
      requestAnimationFrame(drawFestiveFrame);
    }
  }

  document.querySelectorAll(".festive-card").forEach((card) => {
    card.addEventListener("click", () => setEffect(card.dataset.effect));
  });

  toggleFestiveBtn.addEventListener("click", () => {
    festiveRunning = !festiveRunning;
    if (festiveRunning) {
      toggleFestiveBtn.textContent = "Tạm dừng hiệu ứng";
      requestAnimationFrame(drawFestiveFrame);
    } else {
      toggleFestiveBtn.textContent = "Bật lại hiệu ứng";
      ctx.clearRect(0, 0, cw, ch);
    }
  });

  window.addEventListener("resize", resizeCanvas);
  resizeCanvas();
  initParticles();
  if (festiveRunning) {
    spawnFirework();
    requestAnimationFrame(drawFestiveFrame);
  } else {
    toggleFestiveBtn.textContent = "Bật hiệu ứng";
  }
})();
