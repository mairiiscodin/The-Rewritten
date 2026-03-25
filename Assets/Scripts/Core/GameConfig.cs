using UnityEngine;

public enum ObjectName
{
    Empty,
    Ca,
    Chi,
    TheWatcher,
    Em,
    Da,
    Tuong,
    Hoa,
    Cua,         // Khối cửa — dùng với luật "ĐANG ĐÓNG / ĐANG MỞ"
    Choi,        // Khối Chổi
    Ban,         // Khối Bẩn (Bụi Bẩn)
    Giuong,      // Khối Giường
    Chim,        // Khối Chim
    Thoc         // Khối Thóc
}

// === PHÂN LOẠI TỪ VỰNG DÀNH CHO CỤC CHỮ ===

public enum TuLoai
{
    None,
    ChuNgu_Nguoi, // Chỉ Người/Nhân Vật
    ChuNgu_Vat,   // Chỉ Đồ Vật/Môi Trường
    TuNoi,        // Từ Nối (Là, Đang...)
    ViNgu_LuatLe, // Trạng thái/Luật lệ tác động (Đẩy, Thắng...)
    TrangThai     // Các trạng thái đóng/mở
}

public enum TuNguoi
{
    None,
    Chi,            // Chữ "CHỊ"
    TheWatcher,     // Chữ "THE WATCHER"
    Em,             // Chữ "EM"
    KeDich,         // Chữ "KẺ ĐỊCH"
    Nguoi           // Chữ "NGƯỜI" (Role đại diện)
}

public enum TuVat
{
    None,
    Ca,             // Chữ "CÁ"
    Da,             // Chữ "ĐÁ"
    Tuong,          // Chữ "TƯỜNG"
    Hoa,            // Chữ "HOA"
    Cua,            // Chữ "CỬA"
    Choi,           // Chữ "CHỔI"
    Ban,            // Chữ "BẨN"
    Nuoc,           // Chữ "NƯỚC"
    Giuong,         // Chữ "GIƯỜNG"
    Chim,           // Chữ "CHIM"
    Thoc            // Chữ "THÓC"
}

public enum TuNoi
{
    None,
    LA,
    DANG,
    KEP,
    MO,
    VA
}

public enum ViNgu
{
    None,
    BAN,            // "BẠN"
    DAY,            // "ĐẨY"
    DUNG,           // "DỪNG"
    THANG,          // "THẮNG"
    SACH,           // "SẠCH"
    QUET,           // "QUÉT"
    CHIM            // "CHÌM"
}

public enum TrangThai
{
    None,
    MO,
    DONG
}
