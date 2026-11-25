using UnityEngine;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Hợp đồng giao diện (Interface Segregation Principle) cho mọi màn hình con (sub-view) trên Máy Tính Bảng DCA.
    /// Khi muốn thêm một tab mới trên Tablet, chỉ cần tạo 1 class kế thừa <see cref="DCATabletViewBase"/>
    /// và đăng ký vào <see cref="DCATabletScreenController"/> mà không cần sửa logic các tab cũ.
    /// </summary>
    public interface IDCATabletView
    {
        /// <summary>Loại tab định danh view này trong enum TabletView.</summary>
        DCATabletScreenController.TabletView ViewType { get; }

        /// <summary>Tên ngắn hiển thị trên thanh tiêu đề (Header) khi tab đang mở.</summary>
        string ModeLabel { get; }

        /// <summary>Panel UI gốc của tab trong Canvas.</summary>
        GameObject RootPanel { get; }

        /// <summary>True khi tab này đang được hiển thị và hoạt động.</summary>
        bool IsActive { get; }

        /// <summary>Được gọi khi người chơi chuyển sang tab này.</summary>
        void OnEnter();

        /// <summary>Được gọi khi người chơi rời sang tab khác hoặc đóng Tablet.</summary>
        void OnExit();

        /// <summary>Được gọi mỗi frame trong khi tab đang mở (dt là Time.unscaledDeltaTime).</summary>
        void OnTick(float dt);
    }
}
