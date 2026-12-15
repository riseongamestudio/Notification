# RiseOn Notifications

Gói dành cho lập trình viên game cần lịch nhắc cục bộ và các mốc thời gian được lưu bền vững theo trạng thái. Gói khôi phục lời nhắc qua các lần khởi động, chỉ gửi lịch tới hệ điều hành khi ứng dụng chuyển xuống nền và gỡ lịch do mình sở hữu khi người chơi quay lại. Android/iOS dùng Unity Mobile Notifications 2.5.0; Editor dùng mô phỏng. Người kiểm thử chọn Allow/Don't allow trong hộp thoại quyền UI Toolkit của Editor. Lập trình viên đặt thứ tự hiển thị của Editor tại Permission (mặc định 31600, thuộc dải mô phỏng giao diện native); hệ điều hành quyết định thứ tự và giao diện trên thiết bị thật. Hộp thoại Editor theo skin hiện tại, không tạo EventSystem và không có View Prefab vì không xuất hiện trong bản build thật.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Hồ sơ Boot](#hồ-sơ-boot)
- [Giấy phép](#giấy-phép)

## Yêu cầu

| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| Unity 6000.3 | Cài bằng Unity Hub | Editor và Player Android/iOS |
| Odin Inspector | Cài tay SDK có license từ Asset Store | Authoring và điều kiện biên dịch assembly RiseOn |
| com.unity.modules.uielements 1.0.0 | Module Unity tự cài qua package.json | Mô phỏng hộp thoại quyền trong Editor |
| com.unity.mobile.notifications 2.5.0 | UPM tự cài qua package.json | Lập lịch native, quyền, channel, icon và khôi phục sau reboot |
| com.riseon.bootstrapper 4.0.2 | Tự cài qua package.json từ registry RiseOn | NotificationSdk.Boot |
| com.riseon.debug 3.0.3 | Tự cài qua package.json từ registry RiseOn | Lệnh ngoài Final và contract build |
| com.riseon.propositions 2.1.2 | Tự cài qua package.json từ registry RiseOn | Điều kiện rule lúc chạy |
| com.riseon.utils 6.1.3 | Tự cài qua package.json từ registry RiseOn | Điều khiển Settings và CodeRename |
| com.riseon.serializables 3.0.1 | Tự cài qua package.json từ registry RiseOn | Authoring Proposition |

Cài các phụ thuộc qua package.json. Biên dịch thành công không thay thế việc kiểm chứng thông báo được giao trên thiết bị thật.

## Cài đặt

Cấu hình registry RiseOn:

```json
{"scopedRegistries":[{"name":"RiseOn","url":"https://upm.riseongamestudio.com","scopes":["com.riseon"]}]}
```

Sau đó thêm phiên bản trong ví dụ manifest:

<!-- riseon:self-install -->
```json
{"dependencies":{"com.riseon.notifications":"3.1.1"}}
```
<!-- /riseon:self-install -->

**Git URL:** tại **Package Manager > Add package from git URL**, dùng `https://github.com/riseongamestudio/Notifications.git?path=/Core`, với thư mục package là `Core`. **Thư mục local:** dùng `"com.riseon.notifications": "file:D:/Unity/Projects/Notifications/Core"`. Người phát hành đọc [CONTRIBUTING](https://github.com/riseongamestudio/Notifications/blob/com.riseon.notifications/3.1.0/CONTRIBUTING.md) trước khi phát hành lên registry.

## Tổng quan

Khai báo type/nội dung tại Project Settings > RiseOn > Notifications, thêm rule nếu cần, rồi chọn Apply definitions and code. Mỗi definition có GUID .meta riêng; đổi key hoặc di chuyển asset vẫn giữ tùy chọn và lời nhắc đã lưu. Apply ghi runtime catalog, đầu vào đã sinh và Notifications.g.cs vào assembly game đã chọn. Mã C# được ghi thành tệp để Utils CodeRename phân giải được nơi gọi trong cùng assembly, dùng chung formatter với DLL Roslyn. Mở trang, import, Play và build chỉ kiểm tra; các thao tác này không tự Apply.

Rule hỗ trợ độ lệch theo khoảng thời gian, ngày lịch +N với các khung giờ, hoặc N khung giờ hằng ngày có khoảng báo trước. Condition Proposition gốc bằng null nghĩa là vô điều kiện; các lá do game cung cấp phải đọc trạng thái đã tải, không gây tác dụng phụ và chạy đồng bộ. Condition hiện có được đánh giá một lần cho mỗi rule trong mỗi kế hoạch khi xuống nền, trước khi phân giải tập ứng viên hữu hạn.

**Target condition** tùy chọn triển khai `INotificationTargetCondition.Evaluate(NotificationTargetContext target)`. Gán triển khai có thể serialize của game trong bộ chọn Target condition của rule. Nó chạy một lần cho từng ứng viên thực đã phân giải, sau khi Condition hiện có đạt và thời điểm được xác định, trước bước phân giải nội dung hoặc gửi native. Nó phải chạy đồng bộ, không gây tác dụng phụ: chỉ đọc trạng thái game đã tải, không sửa Notifications hoặc khởi động việc bất đồng bộ. Target condition bằng null nghĩa là vô điều kiện; false hoặc exception chỉ loại ứng viên đó, không thay thế hay bù thêm ngoài số lượng hữu hạn đã cấu hình. Exception ghi lại rule và thời điểm ứng viên, đồng thời giữ các rule và lời nhắc mong muốn không liên quan đủ điều kiện xử lý.

Context bất biến cung cấp `Rule` (GUID rule ổn định), `Type`, `At` (thời điểm ứng viên chính xác ở độ phân giải mili giây của kế hoạch ledger/native), `TimeZone` (múi giờ duy nhất được chụp cho kế hoạch này) và `LocalTime` (`At` được đổi theo chính múi giờ đó). Dùng `target.LocalTime.Date` để đọc trạng thái hoàn thành của **ngày đích**. Không suy ngày từ `DateTime.Now` hoặc phân giải lịch lại. Với khung giờ hằng ngày 15:00, xuống nền sau 15:00 sẽ chọn ngày mai; hoàn thành màn hằng ngày hôm nay không được chặn lời nhắc ngày mai. Đúng 15:00, bộ phân giải cũng chọn khung giờ ngày tiếp theo. Chuyển múi giờ có thể khiến ngày local của ứng viên khác ngày UTC.

```csharp
[Serializable]
public sealed class DailyLevelTargetCondition : INotificationTargetCondition {
    public bool Evaluate(NotificationTargetContext target) {
        return DailyLevel.IsReady && DailyLevel.IsUnlocked
            && !DailyLevel.IsCompletedOn(target.LocalTime.Date);
    }
}
```

`DailyLevel` ở trên là API trạng thái đã tải do game sở hữu. Game giữ trách nhiệm kiểm tra sẵn sàng/mở khóa cho cả ngày. Trang Settings, validation, Apply, Revert và sinh catalog không gọi predicate. `Snapshot.Conditions` giữ kết quả quan sát cho toàn rule; `Snapshot.TargetConditions` báo từng context `Target`, `Result` và `Error`. Trạng thái Debug và kiểm tra trong Play hiển thị cả hai quyết định cùng thời điểm ứng viên và múi giờ lập lịch. Rule trả false không hủy lời nhắc mong muốn cùng type; gọi RemoveReminder khi trạng thái không còn cần lời nhắc. Gói không cung cấp manager, giờ yên lặng, lặp vô hạn, bộ đếm badge hoặc tự động điều hướng/Analytics.

## Hướng dẫn nhanh

1. Chọn Create settings, thêm type như EnergyFull, nhập title/body và chọn namespace/assembly game trước khi Apply definitions and code. Danh sách trống không tạo campaign.
2. Thêm rule/Condition/Target condition theo chính sách game. Các biến thể của mỗi type độc lập; nguồn nội dung tùy chỉnh kế thừa NotificationContentSource.Resolve().
3. Liên kết asset Android small-icon đúng kiểu (hình bóng dùng alpha); large icon là tùy chọn. Chọn Apply local notification setup để tắt xin quyền khi Unity iOS khởi chạy, bật lập lịch lại trên Android và dùng lịch không chính xác tuyệt đối. Thao tác này không đổi push capability/remote registration.
4. Apply, đợi biên dịch, rồi cấu hình RiseOn > Bootstrapper để trạng thái game được tải trước khi các rule chạy lúc xuống nền. NotificationSdk.Boot là đường khởi tạo duy nhất.
5. Gắn thao tác thay đổi SDK tại nơi trạng thái/mốc thời gian/điều kiện đủ thực sự thay đổi:

```csharp
var boot = await NotificationSdk.Boot.WhenReady();
if (!boot.AllowsDependents) return;
// Notifications is generated in the selected game namespace.
NotificationResult result = NotificationSdk.SetReminder(
    Notifications.EnergyFull, NotificationWhen.At(fullEnergyAt));
// Remove when energy is full or the reminder is no longer useful.
NotificationSdk.RemoveReminder(Notifications.EnergyFull);
```

Không gọi Set/Remove lại khi tải cùng bản save; ledger tự khôi phục. Khôi phục cloud save, đổi tài khoản, migration đầu tiên và thay đổi điều kiện đủ phát hiện ngoài ứng dụng là các thay đổi trạng thái thật: cập nhật các mục bị ảnh hưởng trong những luồng đó. Tiến trình bị kill mà không pause vẫn giữ trạng thái mong muốn nhưng không tạo lịch OS chưa từng được gửi.

Tạo UI tùy chọn bằng GetEnabled(type)/SetEnabled(type, bool); type mới mặc định bật. Tắt sẽ hủy thông báo đang chờ của type đó nhưng giữ trạng thái mong muốn. Bật lại không phát lại thời điểm đã qua và không xin quyền.

Automatically request permission on app open mặc định bật. Host xin quyền sau Boot và không đợi hộp thoại để báo sẵn sàng. Trong Editor, người kiểm thử phải chọn kết quả quyền; các yêu cầu đang chờ dùng chung một hộp thoại. Allow có hiệu lực trong phiên; Deny cho phép thử RequestPermission lại. Đóng/reset host hoặc thoát Play giữ quyền trước đó và trả Simulation dismissed, không tự cấp quyền. Lập trình viên tự chặn đầu vào gameplay thô nếu cần trong lúc hộp thoại mở. UI Toolkit dùng đầu vào mặc định không cần EventSystem; scene trộn uGUI cần game cấu hình module/action cho backend đang dùng. Tắt tùy chọn để xin quyền sau lời giải thích của game. iOS thường chỉ hỏi một lần; Android 13+ có thể hỏi hai lần sau Deny tùy OS/target, trong khi target <=32 có thể dừng sau một lần từ chối. Vuốt bỏ hộp thoại giữ nguyên quyền. Gọi SDK không bảo đảm hộp thoại sẽ xuất hiện. Chỉ gọi OpenSettings khi người chơi yêu cầu. Giữ tùy chọn tự xin quyền lúc Unity iOS khởi chạy ở trạng thái tắt để chỉ có một bên sở hữu luồng xin quyền.

Chuẩn bị trạng thái game/router trước khi đăng ký: += có thể dispatch ngay và đồng bộ.

```csharp
NotificationSdk.Opened += OnNotificationOpened;
// Dispose the game-owned listener when its owner is destroyed.
NotificationSdk.Opened -= OnNotificationOpened;
```

Lần mở đang chờ giữ thứ tự FIFO khi chưa có listener, kể cả qua khởi động lại. Phản hồi lúc ứng dụng còn chạy được dispatch tự động, không cần polling SDK hoặc đăng ký lại khi resume. Mỗi lần dispatch chụp danh sách handler. Lỗi handler được ghi lại và không tự thử lại. Khử trùng theo từng occurrence giữ lịch sử A-to-B-to-A. Crash sau callback nhưng trước commit Dispatched có thể khiến callback được phát lại sau khởi động; tác dụng phụ quan trọng của game cần tính idempotent theo context.Occurrence. Không có API pull/ack hay cam kết exactly-once tại ranh giới đó.

Khi đổi key, dùng Preview renames, Refactor reviewed callers rồi Apply definitions and code. Preview dùng symbol đã biên dịch và giữ GUID; lỗi/preview lỗi thời dừng trước khi ghi thay vì thay chuỗi văn bản. Revert unapplied authoring khôi phục snapshot authoring đã Apply tại local và không hoàn tác script đã refactor. Kiểm riêng các nhánh #if/Player nằm ngoài context Editor của CodeRename. Xóa type sẽ preview nơi dùng/binding và không thể Apply khi nơi gọi/rule còn dùng type đã xóa.

Người kiểm thử dùng các lệnh Notifications của Debug: Show status, Request permission, Open settings, Schedule test notification, Remove reminder và Clear delivered. Lệnh test thay mục mong muốn của type đã chọn và vẫn cần xuống nền; không có đường gửi ngay. Final không có lệnh. Kiểm tra trong Editor phân tách desired/owned pending/Pending opens và ghi rõ Simulation; việc kiểm tra không tiêu thụ lần mở hoặc đánh giá thêm condition.

Bật Read/Write cho texture icon theo yêu cầu Unity Notifications. Small icon phải vuông và tối thiểu 48 x 48; large icon phải vuông và tối thiểu 192 x 192. Validation chặn binding không xuất được. Enable icon Read/Write là thao tác tường minh; mở trang không đổi importer.

Desktop/WebGL giữ pipeline build thông thường. Notifications Boot ghi một lỗi và trả NotApplicable trước khi tạo host/backend native; Player không được hỗ trợ không cần Notifications catalog. Lời nhắc chỉ được hỗ trợ trên Android/iOS và mô phỏng Editor.

Apply ghi Assets/RiseOn/Notifications/Generated/Notifications.g.cs và asmref GUID cho asmdef đã chọn, chỉ khi lập trình viên chủ động thao tác. Mã sinh yêu cầu ODIN_INSPECTOR. Khi rời trang có thay đổi chưa Apply, chọn Apply definitions and code hoặc Discard authoring edits. Validation/rename chưa hoàn tất cho phép giữ thay đổi để sửa hoặc bỏ khi có snapshot local. Revert unapplied authoring khôi phục snapshot đó và không hoàn tác refactor source hay thiết lập Unity Notifications.

## Thành phần

| Thành phần | Người đọc / contract |
|---|---|
| [Runtime](Runtime/README.md) | Lập trình viên game: vòng đời, kết quả, quyền sở hữu, giới hạn OS |
| [Editor](Editor/README.md) | Người author: Apply, đổi tên, thiết lập, validation |
| [Tests](Tests/README.md) | Người kiểm thử: fixture batchmode cô lập và phạm vi kiểm tra |
| [Generator~](https://github.com/riseongamestudio/Notifications/blob/com.riseon.notifications/3.1.0/Core/Generator~/README.md) | Người bảo trì: build DLL và NTF100 |

## Lịch sử thay đổi

Đọc [CHANGELOG](CHANGELOG.md) khi nâng cấp.

## Hồ sơ Boot

Cấu hình trạng thái bật, chạy blocking/background, bước tiền nhiệm, trọng số, văn bản, hành động khi lỗi và ngưỡng chậm cho từng profile tại Project Settings > RiseOn > Bootstrapper. Gói chỉ khai báo CreateDefaults() và các phụ thuộc bắt buộc; thiết lập nghiệp vụ vẫn nằm ở đây.

Auto khởi động Boot một lần từ scene đầu tiên (scene chưa gán dùng Default). Muốn khởi động tường minh, tắt Auto và gọi BootSdk.Start(BootProfiles.Gameplay) sau khi Apply key profile. Lời gọi trả ngay và trả cùng BootRun khi gọi lặp với cùng profile. Await BootSdk.Completed cho các bước blocking hoặc BootStep.WhenReady() của gói để nhận kết quả bước đó. Đợi trước khi kích hoạt hoặc đợi bước bị tắt sẽ thất bại tường minh; đổi profile sau kích hoạt bị từ chối. Snapshot/Report bao gồm các bước background.

## Giấy phép

Người phân phối đọc [giấy phép MIT](LICENSE.md).
