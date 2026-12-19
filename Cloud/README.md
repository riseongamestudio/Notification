# RiseOn Notification Cloud

Gói dành cho lập trình viên game tích hợp Firebase Cloud Messaging và điều hướng do game sở hữu. Người vận hành gửi ngay từ Unity Editor hoặc lập lịch trong Firebase Console.

Boot đợi Firebase sẵn sàng và hoàn tất đồng bộ chính sách/đăng ký/topic ban đầu. Lỗi truyền tải ban đầu trả Failed có thể thử lại; hủy sẽ hủy khởi động. Lỗi làm mới chính sách về sau giữ một worker có thể hủy với backoff hữu hạn. Boot thành công khi quyền thông báo bị từ chối không đồng nghĩa FCM đã đăng ký.

## Kiểm chứng nền tảng iOS

Đã quan sát việc nhận thông báo foreground trên thiết bị iOS thật ở gate8. Đăng ký FCM/APNs, đồng bộ topic và Opened khi chạy nền/khởi động lạnh trên thiết bị thật chưa được kiểm chứng và vẫn hoãn. Gate Simulator dùng Firebase native stub được inject: simctl push cung cấp cấu trúc payload APNs, còn XCUITest chạm thông báo khi ứng dụng chạy nền, đã kết thúc và đang đợi Boot. Gate bao phủ didReceiveNotificationResponse ở nơi iOS phát callback, truy vấn last-response lúc Unity khởi động lạnh và điều hướng Opened phía managed. Nó không kiểm chứng truyền tải FCM thật hay hành vi APNs.

## Mục lục

- [Kiểm chứng nền tảng iOS](#kiểm-chứng-nền-tảng-ios)
- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Type và sự đồng ý](#type-và-sự-đồng-ý)
- [Mở thông báo](#mở-thông-báo)
- [Gửi và lập lịch](#gửi-và-lập-lịch)
- [Thành phần](#thành-phần)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| Unity 6000.7 | Cài bằng Unity Hub | Editor và Player di động |
| Odin Inspector tương thích Unity 6000.7 | Cài tay SDK có license từ Asset Store | Settings và authoring |
| `com.riseon.notification` 5.0.0 | Tự cài qua package.json từ registry RiseOn | Quyền OS, icon, channel và chạm thông báo iOS |
| `com.riseon.firebase` 6.1.0 | Tự cài qua package.json từ registry RiseOn | Firebase app, kiểm cấu hình, quyền truy cập FCM trong Editor |
| `com.google.firebase.messaging` 13.17.0 | Tự cài qua package.json từ registry RiseOn | Đăng ký FCM, topic, nhận push |
| `com.google.firebase.app` 13.17.0 | Tự cài qua package.json từ registry RiseOn | App SDK ghim cùng Messaging |
| `com.riseon.bootstrap` 4.0.2 | Tự cài qua package.json từ registry RiseOn | Bước khởi động |
| `com.riseon.core` 6.1.3 | Tự cài qua package.json từ registry RiseOn | Điều khiển Project Settings |
| `com.unity.mobile.notifications` 2.5.0 | Tự cài qua package.json bằng Unity Package Manager | Tích hợp Android/iOS |
| `com.unity.modules.uielements` 1.0.0 | Module Unity tự cài qua package.json | Hộp thoại đồng ý |
| `com.riseon.debug` 5.0.7 | Tự cài qua package.json từ registry RiseOn | Chẩn đoán và lệnh QA |
| `com.unity.nuget.newtonsoft-json` 3.2.1 | Tự cài qua package.json bằng Unity Package Manager | Payload và lịch sử gửi |

## Cài đặt

Trong Packages/manifest.json, dùng scope RiseOn com.riseon và com.google.firebase; dùng OpenUPM cho UniTask, LitMotion và EDM4U:

```json
{"scopedRegistries":[{"name":"RiseOn","url":"https://upm.riseongamestudio.com","scopes":["com.riseon","com.google.firebase"]},{"name":"OpenUPM","url":"https://package.openupm.com","scopes":["com.google","com.cysharp","com.annulusgames"]}]}
```

<!-- riseon:self-install -->
```json
{"dependencies":{"com.riseon.notification.cloud":"3.0.0"}}
```
<!-- /riseon:self-install -->

Với checkout local, dùng `file:D:/Unity/Projects/Notification/Core` và `file:D:/Unity/Projects/Notification/Cloud`. Git URL là `https://github.com/riseongamestudio/Notification.git?path=/Cloud` và `https://github.com/riseongamestudio/Notification.git?path=/Core`; không ghim version tag trong URL cài đặt. Khi nâng cấp từ Core ở gốc repo, cần đổi cả path và ref sang bản phát hành tách package.

## Tổng quan

Core sở hữu quyền OS và việc nhận chạm thông báo iOS dùng chung. Cloud đồng bộ các type đang bật, quyền và cohort Firebase. Game sở hữu các lựa chọn trong ứng dụng, banner foreground và router.

## Hướng dẫn nhanh

1. Mở **RiseOn > Notification > Cloud**, tạo Settings và chọn slug game, QA/Production, locale mặc định. Dùng các dự án Firebase riêng cho QA và production.
2. Khai báo các type Notification, chọn Apply runtime để lưu asset và sinh PushTypes.cs dưới Assets/RiseOn/Notification.Cloud/Generated/. Khi đổi ID, dùng Preview renames, xem nơi gọi/số reference rồi Refactor callers và Apply runtime. GUID mỗi type giữ lựa chọn qua đổi tên/khởi động lại. Xóa yêu cầu không còn nơi gọi. Undo asset không hoàn tác refactor script: sau khi Undo asset đã Apply, hãy Redo và đổi ID qua draft/Preview. Apply chặn key không khớp giữa asset và output. Giữ topic suffix và channel ID ổn định qua cập nhật; commit Settings và mã sinh trong repo game.
3. Trong Local Notification, tắt Automatically request permission on app open, Apply catalog và chọn Android small icon. Trong Cloud, chọn target, Check configuration, Preview push setup rồi Apply push setup. Lặp lại cho từng nền tảng được phát hành. Kiểm APNs key trong Cloud Messaging và entitlement trong bản iOS đã ký.
4. Thêm NotificationCloudSdk.Boot vào profile; bước này mặc định chạy Background và yêu cầu Firebase cùng Notification Core. Khi dùng Consent, chạy Consent trước Firebase. Pre-init Android tắt Messaging auto-init và thu thập Analytics khi Cloud bật. Firebase Analytics 5.0.1 áp dụng chính sách thu thập sau Consent và khi lựa chọn thay đổi. Khi Cloud tắt, manifest chỉ đặt cờ Messaging.
5. Trên Unity thread, gọi NotificationCloudSdk.SetLocale(savedGameLocale) trước khi khởi động profile nếu đã biết ngôn ngữ, và mỗi khi đổi ngôn ngữ. Cloud lưu locale của bản cài để dùng lần khởi chạy sau; null chọn locale đã cấu hình.
6. Sau onboarding, xin quyền bằng NotificationSdk.RequestPermission() từ thao tác của người chơi. Sau khi bị từ chối, game có thể cung cấp NotificationSdk.OpenSettings().

Android ghi activity mở thông báo theo launcher manifest: mặc định com.google.firebase.MessagingUnityPlayerActivity hoặc class activity/alias tùy chỉnh đã khai báo. Apply và build lại sau khi đổi launcher.

Không sửa PushTypes.cs bằng tay. Apply so sánh toàn bộ output với Settings đã Apply, gồm cả gate và initializer. Khôi phục tệp/asset đã commit trước khi sửa draft nếu output khác. Nếu ghi output thất bại sau refactor, Apply khôi phục nơi gọi, output và asset. Lỗi khôi phục được báo cùng lỗi gốc để sửa trước khi thử lại.

## Type và sự đồng ý

Type thông thường mặc định bật. Sau Boot thành công, dùng NotificationCloudSdk.IsEnabled(PushTypes.Event) và NotificationCloudSdk.SetEnabled(PushTypes.Event, enabled) cho công tắc trong game. Mỗi type có một Android channel mà người chơi có thể tắt trong Settings OS.

Type yêu cầu đồng ý tường minh cấu hình nội dung và phiên bản nội dung. Gọi await NotificationCloudSdk.RequestConsent(PushTypes.Offer) từ thao tác người chơi để hỏi tối đa một lần cho mỗi quyết định ở phiên bản hiện tại. UI tùy chỉnh có thể gọi NotificationCloudSdk.SetEnabled(PushTypes.Offer, true, "v1") sau khi người chơi chấp thuận phiên bản nội dung đó. Tắt bằng NotificationCloudSdk.SetEnabled(PushTypes.Offer, false). GetConsent trả quyết định/thời điểm/phiên bản; IsEnabled áp dụng phiên bản hiện tại.

Hộp thoại UI Toolkit mặc định theo Light/Dark và cho cuộn nội dung điều khoản. Prefab tùy chỉnh yêu cầu UIDocument ở gốc, các Label consent-title/consent-body và Button consent-accept/consent-decline; gói cung cấp nội dung theo type.

| Type | Topic |
|---|---|
| Thông thường | ro.<game>.<env>.<suffix>.all, .lang.<locale>, .platform.<android-or-ios>, .version.<major>_<minor> và .qa khi bật trong QA |
| Đồng ý tường minh | ro.<game>.<env>.<suffix> |

Tắt type dừng ngay banner/điều hướng Cloud và gỡ topic. Khi offline, việc gỡ được thử lại lúc mở ứng dụng hoặc refresh. Thông báo đã giao tới OS có thể vẫn nằm trong khay. Type quảng bá yêu cầu lưu sự đồng ý tường minh và cho rút lại trong ứng dụng. Tham khảo [Apple 4.5.4](https://developer.apple.com/app-store/review/guidelines/#apple-ecosystem), [chính sách Google Play](https://support.google.com/googleplay/android-developer/answer/9969861), [GDPR Điều 7/21](https://eur-lex.europa.eu/eli/reg/2016/679/oj) và [ePrivacy Điều 13](https://eur-lex.europa.eu/eli/dir/2002/58/oj).

## Mở thông báo

Đăng ký Opened sau khi router/dữ liệu người chơi sẵn sàng; += có thể giao đồng bộ lần chạm đang chờ trên Unity thread. Hủy đăng ký khi thay thế/hủy router. Dùng ReceivedInForeground cho banner trong ứng dụng và dùng cùng handler khi người chơi chạm banner.

```csharp
using RiseOn.Notification.Cloud;

public interface IGameRouter {
    bool CanOpenEvent(string eventId);
    void OpenEvent(string eventId, string campaignId, string tab);
}

public sealed class PushRouting : System.IDisposable {
    private readonly IGameRouter router;

    public PushRouting(IGameRouter readyRouter) {
        router = readyRouter;
        NotificationCloudSdk.Opened += Route;
    }

    public void Dispose() => NotificationCloudSdk.Opened -= Route;

    private void Route(PushMessage message) {
        if (message.Route is not "events/summer" || message.CampaignId is not "summer-launch") return;
        if (!message.Type.Equals(PushTypes.Event) || !router.CanOpenEvent("summer")) return;
        var tab = message.Data.TryGetValue("tab", out var value) && value is "challenges" ? "challenges" : "overview";
        router.OpenEvent("summer", message.CampaignId, tab);
    }
}
```

Payload từ Console yêu cầu ro_v=1, ro_kind=event (đúng ID type), ro_campaign_id=summer-launch, ro_route=events/summer và tab=challenges tùy chọn. Route/schema không nhận diện chỉ mở ứng dụng. Hàng đợi chạm/nhận chỉ tồn tại trong cùng tiến trình.

## Gửi và lập lịch

Trong Compose, kiểm project ID, app ID và môi trường. Game chỉ có Android hoặc iOS cần cấu hình hợp lệ cho nền tảng đó; mọi cấu hình đang có đều phải hợp lệ và chỉ tới cùng dự án. Chọn quyền truy cập dưới RiseOn > Firebase; Cloud dùng facade Firebase và không lưu credential.

| Quyền truy cập | Gửi/kiểm tra trong Compose |
|---|---|
| Firebase CLI | Không có lệnh bearer FCM công khai; trang liên kết tới các lựa chọn khác |
| Google Cloud CLI (ADC) | Tài khoản Google, không cần service-account key |
| Service Account | Chọn JSON nằm ngoài project trên trang Firebase |

Cài gcloud, chọn chế độ và dùng Sign in để chạy gcloud auth application-default login trong terminal. Đăng nhập xong chọn Refresh. Firebase CLI login hay gcloud auth login không thay thế ADC. Firebase lấy print-access-token, cache tới trước thời điểm hết hạn một phút, hiển thị email tokeninfo hoặc gcloud ADC và cấp bearer cùng x-goog-user-project cho target đã xác minh. Không cần set-quota-project.

Tài khoản cần cloudmessaging.messages.create (Firebase Cloud Messaging API Admin); ADC còn cần serviceusage.services.use (Service Usage Consumer). Bật Firebase Cloud Messaging API (fcm.googleapis.com). Lỗi 401 yêu cầu đăng nhập lại/kiểm tra/Refresh; 403 chỉ tới IAM/scope; API bị tắt được báo riêng. Tham khảo [ADC và REST](https://cloud.google.com/docs/authentication/rest).

Chọn type/target, soạn nội dung rồi Preview payload. Type đồng ý tường minh chỉ cho phép topic opt-in đã cấu hình. Validate without sending dùng FCM validate_only. Send notification yêu cầu gõ lại đúng project ID và target cho production hoặc .all. Tạo preview lại nếu project, tài khoản hoặc draft đổi. Lịch sử đã che token/FID lưu tại UserSettings/RiseOn/Notification.Cloud/history.jsonl. Analytics label hỗ trợ so sánh giao nhận trong Console. Tham khảo [FCM HTTP v1](https://firebase.google.com/docs/reference/fcm/rest/v1/projects.messages/send).

Open Notification Composer mở cấu hình lịch, múi giờ, lặp, đối tượng Analytics hoặc A/B test trong Firebase Console của dự án đã xác minh. Campaign đồng ý tường minh phải chọn topic đã opt-in và đúng ID type trong data. Gửi từ Console tới Android phải chọn channel ID đã khai báo cho type; Compose tự điền. Tham khảo [Firebase Composer](https://firebase.google.com/docs/cloud-messaging/send/firebase-console).

QA kiểm trên thiết bị thật bằng token/FID đã xác minh, chạm lúc ứng dụng đang chạy/khởi động lạnh, channel bị tắt, ảnh iOS qua Notification Service Extension và chữ ký/môi trường APNs đúng. Debug Notification Cloud ngoài Final cung cấp trạng thái và lệnh mô phỏng chạm/foreground. Android Firebase Messaging 13.17 dùng RegisterAsync và RegistrationReceived cho FID khi firebase_messaging_installation_id_enabled=true; GetTokenAsync/TokenReceived đã deprecated bị tắt trong chế độ đó. Sao chép QA registration ID và dùng Test FID trong Compose. firebase_messaging_auto_init_enabled=false chỉ tắt đăng ký tự động; Cloud đăng ký tường minh sau khi chính sách/quyền cho phép. Tham khảo [source Unity 13.17](https://github.com/firebase/firebase-unity-sdk/blob/v13.17.0/messaging/src/FirebaseMessaging.cs), [Android FCM](https://firebase.google.com/docs/cloud-messaging/android/get-started) và [target HTTP v1](https://firebase.google.com/docs/reference/fcm/rest/v1/projects.messages#Message).

## Thành phần

| Thành phần | Người đọc |
|---|---|
| [NotificationCloudSdk và PushTypes](#hướng-dẫn-nhanh) | Lập trình viên game: Boot, lựa chọn, locale, callback |
| [Thiết lập Cloud](#hướng-dẫn-nhanh) | Người build: cấu hình, channel, icon, APNs |
| [Compose](#gửi-và-lập-lịch) | Người vận hành: soạn, kiểm tra, gửi, xem lịch sử |

## Lịch sử thay đổi

Đọc [CHANGELOG](CHANGELOG.md).

## Giấy phép

Xem [LICENSE](LICENSE.md).
