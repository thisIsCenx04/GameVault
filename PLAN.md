# GameVault V2 — Kế hoạch phát triển ứng dụng quản lý game với ME3

## Bàn giao giữa các phiên

- **P2.9 FE-13/15/16/20** quét Steam từ Registry hoặc thư mục chỉ định, nhiều thư viện, nhận diện executable, quét lại theo đường dẫn và AppId. Migration SteamIdentity. Build Release và test theo AGENTS.md đạt 91/91, scripts/test-desktop.ps1 đạt 7/7 gồm quét hai lần không trùng. Thử với VDF và manifest giả, chưa quét Registry hay Steam thật. Game chưa có định nghĩa và có nhiều ứng viên sẽ được bỏ qua. Tiếp theo FE-14 quét thư mục tùy chọn.

- **P2.8 FE-155** definitions/nightreign.json được đóng gói, xác thực schema, trùng ID/tên tệp và phân biệt launcher. Build Release và test theo AGENTS.md đạt 83/83.

- **P2.7 FE-09** liên kết PNG/JPEG làm ảnh bìa, banner và logo trong form. Migration GameArtwork. Build Release và test theo AGENTS.md đạt 73/73, scripts/test-desktop.ps1 đạt 7/7 với PNG giả và ảnh hỏng. Chưa thử riêng hộp thoại chọn ảnh.

- **P2.6 FE-08** thêm và rời nhiều bộ sưu tập bằng tên phân cách dấu phẩy khi sửa game, lọc kết hợp. Migration GameCollections, build Release và test theo AGENTS.md đạt 70/70, scripts/test-desktop.ps1 đạt 7/7.

- Điều phối dự án theo AGENTS.md. Codex CLI 0.145.0 đọc cấu hình Astra 6.3 medium, 4 luồng và độ sâu 1 qua `config/read`. Đã kiểm tra 3 file vai trò bằng tomllib và chạy thử 3 nhóm chỉ đọc với model chỉ định trực tiếp. Chưa kiểm chứng tự chọn vai trò trong phiên mới.
- **P2.5 FE-07 đã đạt trên Windows x64.** Nút sao lưu yêu thích theo ID game. Bộ lọc yêu thích kết hợp với tìm kiếm và FE-06. Migration GameFavorites thêm games.is_favorite, mặc định tắt cho game cũ.
- `dotnet test GameVault.slnx -c Release --filter 'FullyQualifiedName~Favorite|FullyQualifiedName~LibraryUpgrade'` đạt 5/5. Restore, build Release và test theo AGENTS.md đạt 67/67, không lỗi hay cảnh báo. `./scripts/test-desktop.ps1` đạt 7/7 với dữ liệu giả, gồm đổi tên, mở lại, bỏ thích khi lọc và giữ nguyên lựa chọn khi SQLite bị khóa. Đã xem hai giao diện, Impeccable detect --json --changed không báo lỗi. Nút sao được thử bằng UI Automation, chưa thử riêng phím Space.
- **P2.4 FE-06 đã đạt trên Windows x64.** Lọc kết hợp tên, nền tảng của bản cài, thể loại và trạng thái chơi. Các trường tùy chọn do người dùng nhập khi thêm hoặc sửa. Thể loại phân cách bằng dấu phẩy. Game cũ có thể tìm qua Chưa phân loại. Chưa tự nhận diện từ Steam.
- Migration LibraryFilters thêm platforms, genres, game_genres, liên kết nền tảng và trạng thái. Đã kiểm tra DB mới, nâng cấp từ GameLibrary và đọc lại bản sao lưu bằng SQLite tạm. Restore, build Release và test theo AGENTS.md đạt 63/63, không lỗi hay cảnh báo. `./scripts/test-desktop.ps1` đạt 7/7, bao gồm đổi bộ lọc, xóa truy vấn và sửa/xóa game khi đang lọc. Đã xem hai giao diện, Impeccable detect --json --changed không báo lỗi. Đã kiểm tra Esc và Alt+F4, chọn mục qua UI Automation, chưa thử riêng phím mũi tên trong danh sách thả xuống.
- **P2.3 FE-05 đã đạt trên Windows x64.** Tìm theo một phần tên ngay khi nhập, bỏ khoảng trắng đầu cuối, bỏ qua hoa thường, giữ dấu và thứ tự. Lọc lại sau khi thêm, sửa, xóa. Phân biệt thư viện trống với không có kết quả.
- `dotnet test tests/GameVault.UnitTests -c Release --filter FullyQualifiedName~GameSearchTests` đạt 7/7. Restore, build Release và test theo AGENTS.md đạt 58/58, 0 lỗi và cảnh báo. `./scripts/test-desktop.ps1` đạt 7/7, gồm lọc và thao tác với hai game giả. Đã xem ảnh sáng/tối và chạy Impeccable detect --json --changed, không có cảnh báo. Chưa thử riêng phím truy cập Alt+T.

- **P2.1 đã đạt trên Windows x64, P2 chưa hoàn thành.** FE-01 hiển thị thư viện từ SQLite. Migration GameLibrary thêm games, game_installations và game_executables, giữ thiết lập P1 và tạo backup khi nâng cấp.
- FE-02 thêm game thủ công từ đường dẫn tuyệt đối tới file .exe có sẵn. Chỉ lưu tham chiếu, kiểm tra trùng theo đường dẫn chuẩn hóa không phân biệt hoa thường. Chưa nhận diện các liên kết khác đường dẫn tới cùng một file. Thư viện dùng giao diện sáng/tối theo hướng dẫn Impeccable.
- `dotnet test tests/GameVault.IntegrationTests -c Release --filter FullyQualifiedName~GameLibraryTests` đạt 3/3. Restore, build Release, test theo AGENTS.md đạt 45/45, 0 lỗi và cảnh báo. `./scripts/test-desktop.ps1` đạt 6/6 với fixture giả, gồm nhập đường dẫn, thiếu tên, trùng, hủy và mở lại. Đã xem ảnh cửa sổ ở cả hai giao diện. Chưa thử riêng hộp thoại chọn file Windows.
- Kiểm tra thiết kế tự động trên Windows dùng Impeccable trong `.agents/skills/impeccable` (cài riêng theo máy, nguồn pbakaus/impeccable tại 5b8a57f). `.codex/hooks.json` chạy sau chỉnh sửa và cuối lượt khi Codex đã nạp và tin cậy hook. `.agents/skills/impeccable/scripts/impeccable.cmd hooks status` báo wired, mô phỏng apply_patch nhận MainWindow.xaml. XAML chỉ được quét dạng text. Trên máy mới cần cài skill vào cùng vị trí và duyệt hook trong Codex.
- Test ThemeContrastTests tự chạy trong xUnit và CI, không phụ thuộc Impeccable. Đã thử trên bản sao có độ tương phản 1:1 và xác nhận test báo lỗi. Restore, build Release và test theo AGENTS.md đạt 47/47 sau khi trả lại bảng màu đúng. Kiểm tra cặp màu nền đặc không thay thế kiểm tra hiển thị thực tế.
- **P2.2 đã đạt trên Windows x64.** FE-03 sửa tên và đường dẫn, giữ ID, chặn đường dẫn trùng và bản ghi đã thay đổi. FE-04 xác nhận theo tên và đường dẫn trước khi xóa liên kết trong SQLite, giữ nguyên file game. Có thể hủy hoặc thêm lại game.
- Test lọc GameLibraryTests đạt 7/7. Restore, build Release và test theo AGENTS.md đạt 51/51, 0 lỗi và cảnh báo. `./scripts/test-desktop.ps1` đạt 7/7, đã kiểm tra hủy, xác nhận, mở lại và nội dung file giả. Đã xem giao diện xác nhận tối, Impeccable detect --json --changed không báo lỗi.

### Kết quả P1 đã chốt ngày 2026-12-29
- P1.1 Desktop dùng Microsoft.Extensions.Hosting 10.0.16, tạo MainWindow qua DI và chờ Host dừng khi đóng cửa sổ. Cấu hình được đọc từ thư mục ứng dụng. Lỗi khởi động hiện hộp thoại và trả mã 1.
- P1.2 dùng EF Core SQLite 10.0.16. Trước khi mở cửa sổ, chạy migration InitialSettings tạo app_settings và thiết lập theme mặc định dark. Kiểm tra lịch sử migration, bật foreign key, sao lưu SQLite và kiểm tra bản sao trước khi nâng cấp DB hiện có. Dữ liệu mặc định ở %LOCALAPPDATA%/GameVault/Database/gamevault.db. Biến môi trường `GameVault__DataDirectory` thay thư mục gốc khi kiểm thử bằng đường dẫn tuyệt đối.
- P0 chưa có DB phát hành, dùng SQLite giả có dữ liệu cũ để kiểm tra nâng cấp. Test database ở tests/GameVault.IntegrationTests/Infrastructure/DatabaseTests.cs.
- P1.3 đã thêm Serilog, giữ tối đa 14 file trong Logs, chỉ ghi UTC, mức độ, thao tác và tên loại lỗi. Kiểm tra lỗi cấu hình, DB và dữ liệu nhạy cảm. Build Release và test theo AGENTS.md đạt 40/40, script Desktop đạt 4/4. Chưa gây lỗi Dispatcher trực tiếp.
- P1.4 dùng CommunityToolkit.Mvvm, MainWindowViewModel và IThemeStore. Lưu giao diện qua SQLite trước khi đổi trạng thái hiển thị. Build Release và test theo AGENTS.md đạt 41/41. `./scripts/test-desktop.ps1` đạt 4/4, gồm kích hoạt nút đổi giao diện và đọc lại nhãn sau khi mở lại.
- P1.5 đã dựng khung WPF với 10 mục, hai bảng màu và minh họa vector. Đã xem ảnh cửa sổ thử ở hai chế độ trên Windows. Build Release và test theo AGENTS.md đạt 41/41, script Desktop đạt 4/4. Các chức năng từ P2 trở đi mới hiển thị nội dung giới thiệu.
- P1.6 đã kết nối điều hướng 10 mục và 3 lối tắt, Esc về trang chủ, Ctrl+L tới thư viện. Build Release và test theo AGENTS.md đạt 41/41. Script Desktop đạt 4/4, đã kiểm tra từng mục, 3 lối tắt, Esc và Alt+F4 bằng UI Automation và thông điệp bàn phím. Chưa thử riêng Ctrl+L.
- P1.7 trên SDK 10.0.405, restore, build Release và test theo AGENTS.md đạt 41/41, 0 lỗi, 0 cảnh báo. `./scripts/test-desktop.ps1` đạt 6/6 trên thư mục tạm, kiểm tra đổi tối → sáng, khóa DB khi ghi và giữ giao diện cũ, đổi lại từ Cài đặt, mở lại, DB hỏng, cấu hình sai và kiểm tra log. Một lần đóng bằng thông điệp Alt+F4 sau lỗi ghi bị timeout, chưa xác định nguyên nhân. Đã bổ sung chờ nút hoạt động và kiểm tra cả đóng cửa sổ thông thường lẫn Alt+F4.

### Kết quả P0 đã chốt ngày 2026-12-29
- Windows x64, `dotnet --info` báo SDK 10.0.405. PowerShell chặn `./scripts/verify.ps1` chưa ký. Chạy riêng restore, build Release và test theo AGENTS.md thành công, 0 cảnh báo, 3/3 test nền đạt. Chưa mở WPF hoặc chạy ME3, Daybreak.
- Đã sửa .gitignore để Git theo dõi project GameVault.Integrations.ME3 có sẵn trên máy. Sau mỗi công việc, merge nhánh con vào `dev` local, kiểm thử tích hợp rồi publish `dev` theo [AGENTS.md](AGENTS.md).
- Bản checkout sạch sau sửa .gitignore đạt 3/3 test nền. Đã thêm hai fixture Nightreign giả và Tomlyn 2.11.6 trong project test. `dotnet test tests/GameVault.IntegrationTests -c Release --filter FullyQualifiedName~Me3ProfileFixtureTests` đạt 2/2. Chạy lại restore, build Release, test toàn solution theo AGENTS.md đạt 5/5, 0 cảnh báo. Đã kiểm tra cú pháp lỗi, đường dẫn Unicode, package, native và trường lạ qua vòng đọc–ghi–đọc trong bộ nhớ.
- P0.2 đã chuyển Tomlyn sang Integrations.ME3. Me3ProfileExporter kiểm tra profileVersion v1, đổi path của packages và natives thành đường dẫn tuyệt đối theo nguồn, đọc lại file tạm và so sánh ngữ nghĩa trước khi xuất sang file mới. Test đối chiếu SHA-256 nguồn. Chưa kiểm tra đầy đủ schema game, sự tồn tại của mod hay đường dẫn trong trường lạ.
- `dotnet test tests/GameVault.IntegrationTests -c Release --filter FullyQualifiedName~Me3ProfileExporterTests` đạt 12/12. Restore, build Release và test theo AGENTS.md đạt 17/17, 0 cảnh báo.
- P0.3 (FE-81, FE-82, TC-24) dùng tiến trình giả, truyền bộ nhận diện vào LaunchTracker. Đã kiểm tra đối số Unicode, launcher thoát trước game, PID và thời gian UTC, lỗi khởi chạy, mã thoát, timeout và hủy. `dotnet test tests/GameVault.IntegrationTests -c Release --filter FullyQualifiedName~LaunchTrackerTests` đạt 5/5. Restore, build Release và test toàn bộ đạt 22/22, 0 cảnh báo.
- P0.4 kiểm tra metadata trên Windows x64 thấy me3.exe 0.14.0, nightreign.exe 1.3.3.0, Steam build 22818764. Đã dùng Me3ProfileExporter xuất bản tạm của profile Nightreign v1 cài trên máy, đối chiếu 3 package và 8 native đều tồn tại và trỏ đúng, savefile giữ nguyên, SHA-256 nguồn không đổi. Đã dọn bản tạm, không lưu cấu hình cá nhân trong Git.
- P0.5 (TC-11–TC-13) thử một file giả trong thư mục riêng. ZIP, SHA-256 archive và nội dung, backup trước restore, staging, nhật ký, chặn khi game chạy, kiểm tra sau thay thế. Test mô phỏng trạng thái gián đoạn, lỗi I/O, hủy và xung đột, chưa thử mất điện hoặc đầy ổ. `dotnet test tests/GameVault.IntegrationTests -c Release --filter FullyQualifiedName~SaveRecoveryTests` đạt 11/11. Restore, build Release và test toàn solution theo AGENTS.md đạt 33/33, 0 cảnh báo.
- Quyết định trước P1 giữ `saveIsolation=false`. Profile khai báo savefile đuôi .co2 và cấu hình NRSC cũng đặt phần mở rộng co2. Chưa biết thành phần nào ghi save. Không dùng PoC một file cho save thật.
- P0.4b ngày 2026-12-29, quan sát chỉ đọc phiên người dùng mở bằng profile nguồn. Me3_Manager → me3.exe → me3-launcher.exe → nightreign.exe. Đường dẫn game khớp Steam. Trong 8 native của profile, 7 DLL đang bật đều được nạp đúng đường dẫn, gồm nrsc.dll. DLL tắt không xuất hiện. Sau khi thoát chỉ còn Manager trong chuỗi này. Theo dõi nightreign.exe theo PID và thời gian bắt đầu, không tính thời gian Manager.
- Game bắt đầu 00:55:28 UTC. Metadata file .co2 khớp tên trong profile và .co2.bak cùng cập nhật lúc 00:57:30 UTC, .sl2 giữ mốc cũ. Không đọc nội dung save. Thời điểm ghi file không xác định chính xác giờ thoát hoặc DLL thực hiện ghi.
- P0.4c ảnh người dùng cung cấp ghi Daybreak 2.1.9-Hotfix1 (2.1.9.1). Đây là phiên bản gói dùng làm mốc PoC. Chưa đối chiếu từng binary hoặc chạy profile xuất từ GameVault. Chỉ thử bản xuất và vai trò DLL trên môi trường cô lập khi được phép.

## 1. Mục tiêu và cách chạy

GameVault là ứng dụng Windows 10/11 x64 dành cho một người dùng. Luồng MVP là chọn Nightreign → chọn Daybreak → bật/tắt mod → kiểm tra file → backup → chạy qua ME3 → theo dõi process game → backup khi thoát. Library, thống kê và backup dùng được cục bộ khi chưa cài ME3. Steam, game và cập nhật có thể có yêu cầu mạng riêng.

Giải nén và mở thư mục chứa GameVault.slnx, AGENTS.md và PLAN.md trong Codex. Dùng .NET 10 SDK trên Windows, cho phép NuGet tải gói test lần đầu. Từ thư mục gốc chạy trong PowerShell.

~~~powershell
dotnet --info
./scripts/verify.ps1
dotnet run --project src/GameVault.Desktop/GameVault.Desktop.csproj -c Release --no-build
~~~

Script verify chạy restore, build Release và xUnit. Nếu môi trường hạn chế script, dùng từng lệnh trong AGENTS.md. Chạy thêm `./scripts/test-desktop.ps1` trên Windows có phiên đồ họa để kiểm tra WPF bằng bản sao tạm. Không cần Steam hay ME3. Ứng dụng hiện có điều hướng, giao diện sáng/tối và lưu thiết lập cục bộ.

### Phạm vi và trách nhiệm

| Thành phần | Trách nhiệm |
|---|---|
| GameVault | Library, import, phiên bản mod, chỉnh profile, kiểm tra xung đột, điều phối launch, backup, thống kê |
| ME3 cài độc lập | Đọc cấu hình .me3, áp dụng package và native, thực thi thứ tự nạp, khởi chạy game modded |
| Steam hoặc launcher gốc | Chạy Vanilla, quản lý cài đặt và đồng bộ tùy game |
| Người dùng | Chọn nguồn mod đáng tin, xác nhận DLL và quyết định xử lý xung đột dữ liệu |

Ưu tiên Nightreign + Daybreak trong V1.0. Elden Ring ở V2.0. Chỉ thêm Sekiro, Armored Core VI hoặc Dark Souls III sau kiểm thử từng phiên bản. Game khác dùng Library, Playtime và đường dẫn save thủ công. Skyrim, Cyberpunk hoặc game cần loader khác nằm ngoài tích hợp ME3 ban đầu.

## 2. Roadmap và nghiệm thu

Ước lượng cho một người làm 3–4 giờ/ngày, 6 ngày/tuần. MVP P0–P6 cần 29–41 ngày. Desktop P0–P11 cần 56–81 ngày, khoảng 168–324 giờ, dự phòng thêm 2–3 tuần. Cloud và loader mới chưa tính. P0 là thử nghiệm kỹ thuật. Chốt schema và giao diện sau khi có kết quả.

| Phase | Ngày | Công việc và đầu ra nghiệm thu |
|---|---:|---|
| P0 · PoC | 3–5 | Chứng minh vòng đọc–ghi TOML, CLI, process và save. Xem checklist dưới. |
| P1 · Nền tảng | 3–4 | Khởi tạo Git nếu cần, DI, EF Core SQLite, migration đầu, logging, xử lý lỗi, MVVM, theme và navigation. Mở lại app vẫn đọc được dữ liệu mẫu. |
| P2 · Library | 4–5 | CRUD, nhận diện Steam, Game Definition, tìm kiếm, Game Details. Quét lại không sinh bản cài trùng. |
| P3 · ME3 | 5–7 | Detector, adapter, parser, generator, validator, preview và settings. Import profile hợp lệ, giữ trường lạ, báo file thiếu và xuất bản sao dùng được. |
| P4 · Profile và mod | 5–7 | Clone, đổi profile, import folder/DLL, toggle, thứ tự nạp, báo trùng. Đổi A → B → A không thay cấu hình A. |
| P5 · Save | 5–7 | ZIP, manifest, SHA-256, restore, khóa, retention và timeline. Phục hồi đúng byte trên fixture, rollback được khi lỗi giữa chừng. |
| P6 · Launch | 4–6 | Vanilla/ME3, backup trước/sau, theo dõi game, tray và recovery. Một lần chơi tạo đúng một session, không tính thời gian launcher. Nghiệm thu V1.0. |
| P7 · Mod nâng cao | 7–10 | Archive, kho quản lý, nhiều phiên bản, dependency, editor, file watcher. Cập nhật một profile không ảnh hưởng profile khác. |
| P8 · Lịch sử | 5–8 | Snapshot, compare, rollback, export, kiểm tra save. Phục hồi cả cấu hình và dữ liệu mẫu. Chỉ mở tách save khi đã xác minh. V1.5. |
| P9 · Build | 4–6 | Template, trường động, relic, ảnh, so sánh, liên kết backup. Export rồi import JSON giữ nguyên build. |
| P10 · Thống kê | 5–7 | Dashboard, biểu đồ, calendar, metadata, collection, Elden Ring. Tổng khớp session mẫu và kiểm thử game thứ hai riêng. |
| P11 · Phát hành | 6–9 | Regression, hiệu năng, DB recovery, installer, CI, tài liệu. Cài sạch, nâng cấp và gỡ app giữ dữ liệu cá nhân. V2.0. |

### Checklist P0

- [x] P0.1 Chạy kiểm tra nền, ghi phiên bản SDK và kết quả. Tạo profile giả có package, native, đường dẫn Unicode, trường lạ và biến thể sai cú pháp.
- [x] P0.2 Dùng console PoC tạm hoặc integration test đọc TOML, kiểm tra phiên bản, chuyển đường dẫn theo thư mục nguồn và xuất sang thư mục khác. Đọc lại, so sánh ngữ nghĩa và checksum file gốc.
- [x] P0.3 Dùng launcher giả kiểm tra đối số, trường hợp lỗi, launcher kết thúc sớm, timeout và game thoát. Không khởi chạy DLL thật trong CI.
- [x] P0.4a Kiểm tra tĩnh metadata, đường dẫn, bản sao profile và cấu hình liên quan đến save.
- [x] P0.4b Đối chiếu đường dẫn native của bản sao với lần chạy trực tiếp. Xác định process thật và file save cập nhật trong phiên.
- [x] P0.4c Xác nhận phiên bản gói Daybreak qua ảnh người dùng cung cấp.
- [x] P0.5 Kiểm tra backup, restore trên dữ liệu tách biệt. Nếu DLL khác quản lý save, giữ tách save ở trạng thái chưa hỗ trợ đến khi chứng minh tương thích. Ghi quyết định trước P1.

## 3. Danh mục tính năng

M01–M10 và M13 là các module cốt lõi, chia giao hàng theo roadmap. M11–M12 dành cho V2.0. Checklist liệt kê cả chức năng nâng cao, không dùng toàn bộ danh mục làm điều kiện phát hành MVP.

### M01 · Game Library

- [x] FE-01 · Xem thư viện
- [x] FE-02 · Thêm game
- [x] FE-03 · Sửa thông tin
- [x] FE-04 · Xóa khỏi thư viện, giữ file game
- [x] FE-05 · Tìm kiếm
- [x] FE-06 · Lọc theo nền tảng, thể loại và trạng thái
- [x] FE-07 · Yêu thích
- [x] FE-08 · Bộ sưu tập
- [x] FE-09 · Đổi cover, banner và logo
- [ ] FE-10 · Xem chi tiết
- [ ] FE-11 · Mở thư mục cài đặt
- [ ] FE-12 · Trạng thái chơi

### M02 · Game Detection

- [x] FE-13 · Quét thư viện Steam
- [ ] FE-14 · Quét thư mục tùy chọn
- [x] FE-15 · Nhận diện bản cài
- [x] FE-16 · Nhận diện executable
- [ ] FE-17 · Phát hiện game đã gỡ
- [ ] FE-18 · Đọc phiên bản nếu có
- [ ] FE-19 · Kiểm tra adapter tương thích
- [x] FE-20 · Quét lại

### M03 · ME3 Integration

- [ ] FE-21 · Tìm ME3
- [ ] FE-22 · Chọn đường dẫn thủ công
- [ ] FE-23 · Đọc phiên bản
- [ ] FE-24 · Kiểm tra bản cài
- [ ] FE-25 · Import profile .me3
- [ ] FE-26 · Parse TOML
- [ ] FE-27 · Sinh cấu hình
- [ ] FE-28 · Export profile
- [ ] FE-29 · Validate cấu hình
- [ ] FE-30 · Launch qua ME3
- [ ] FE-31 · Xem log
- [ ] FE-32 · Kiểm tra cập nhật
- [ ] FE-33 · Preview TOML
- [ ] FE-34 · Backup cấu hình

### M04 · Mod Management

- [ ] FE-35 · Danh sách mod
- [ ] FE-36 · Import thư mục
- [ ] FE-37 · Import ZIP
- [ ] FE-38 · Import RAR/7Z
- [ ] FE-39 · Import DLL
- [ ] FE-40 · Bật mod
- [ ] FE-41 · Tắt mod
- [ ] FE-42 · Gỡ khỏi kho
- [ ] FE-43 · Sửa metadata
- [ ] FE-44 · Quản lý phiên bản
- [ ] FE-45 · Nâng cấp
- [ ] FE-46 · Hạ phiên bản
- [ ] FE-47 · Thứ tự nạp
- [ ] FE-48 · Xem file
- [ ] FE-49 · Dependency
- [ ] FE-50 · Mở thư mục
- [ ] FE-51 · Sửa cấu hình
- [ ] FE-52 · Gán vào profile

### M05 · Conflict Detection

- [ ] FE-53 · Quét trùng đường dẫn
- [ ] FE-54 · Nhận diện file cùng nội dung
- [ ] FE-55 · Thiếu dependency
- [ ] FE-56 · ID package trùng
- [ ] FE-57 · Chu trình thứ tự nạp
- [ ] FE-58 · File mod thiếu
- [ ] FE-59 · Chi tiết xung đột
- [ ] FE-60 · Quy tắc xử lý
- [ ] FE-61 · Quét lại

### M06 · Profile Management

- [ ] FE-62 · Tạo
- [ ] FE-63 · Sửa
- [ ] FE-64 · Xóa
- [ ] FE-65 · Nhân bản
- [ ] FE-66 · Đặt mặc định
- [ ] FE-67 · Chuyển profile
- [ ] FE-68 · Import
- [ ] FE-69 · Export
- [ ] FE-70 · So sánh
- [ ] FE-71 · Lịch sử
- [ ] FE-72 · Khôi phục phiên bản
- [ ] FE-73 · Cấu hình save
- [ ] FE-74 · Chính sách backup

### M07 · Launcher

- [ ] FE-75 · Chạy Vanilla
- [ ] FE-76 · Chạy modded
- [ ] FE-77 · Chọn profile
- [ ] FE-78 · Tham số khởi chạy
- [ ] FE-79 · Kiểm tra trước launch
- [ ] FE-80 · Backup trước launch
- [ ] FE-81 · Theo dõi launch
- [ ] FE-82 · Phát hiện launch lỗi
- [ ] FE-83 · Tác vụ sau thoát
- [ ] FE-84 · Lịch sử launch

### M08 · Save Management

- [ ] FE-85 · Nhận diện vị trí
- [ ] FE-86 · Chọn đường dẫn
- [ ] FE-87 · Backup thủ công
- [ ] FE-88 · Backup trước chơi
- [ ] FE-89 · Backup sau chơi
- [ ] FE-90 · Backup định kỳ
- [ ] FE-91 · Backup khi thay đổi
- [ ] FE-92 · Timeline
- [ ] FE-93 · Restore
- [ ] FE-94 · Đổi tên
- [ ] FE-95 · Khóa
- [ ] FE-96 · Xóa
- [ ] FE-97 · Kiểm tra toàn vẹn
- [ ] FE-98 · Retention
- [ ] FE-99 · Export
- [ ] FE-100 · Import
- [ ] FE-101 · Bỏ qua save không đổi
- [ ] FE-102 · Lịch sử restore
- [ ] FE-103 · Dung lượng

### M09 · Playtime

- [ ] FE-104 · Phát hiện game
- [ ] FE-105 · Mở session
- [ ] FE-106 · Đóng session
- [ ] FE-107 · Thời lượng theo profile
- [ ] FE-108 · Mở ngoài app
- [ ] FE-109 · Phục hồi session gián đoạn
- [ ] FE-110 · Xử lý sleep
- [ ] FE-111 · Xem lịch sử
- [ ] FE-112 · Sửa session

### M10 · Background

- [ ] FE-113 · System tray
- [ ] FE-114 · Khởi động cùng Windows
- [ ] FE-115 · Theo dõi game
- [ ] FE-116 · Hàng đợi backup
- [ ] FE-117 · Theo dõi file mod
- [ ] FE-118 · Theo dõi profile
- [ ] FE-119 · Thông báo
- [ ] FE-120 · Dọn theo lịch

### M11 · Character Build

- [ ] FE-121 · Tạo build
- [ ] FE-122 · Sửa build
- [ ] FE-123 · Template
- [ ] FE-124 · Trang bị
- [ ] FE-125 · Thuộc tính nhân vật
- [ ] FE-126 · Relic
- [ ] FE-127 · Ảnh
- [ ] FE-128 · Gắn profile
- [ ] FE-129 · Gắn backup
- [ ] FE-130 · So sánh
- [ ] FE-131 · Import/export
- [ ] FE-132 · Đánh giá

### M12 · Statistics

- [ ] FE-133 · Dashboard
- [ ] FE-134 · Theo ngày
- [ ] FE-135 · Theo tuần
- [ ] FE-136 · Theo tháng
- [ ] FE-137 · Top game
- [ ] FE-138 · Theo profile
- [ ] FE-139 · Lịch hoạt động
- [ ] FE-140 · Dung lượng backup
- [ ] FE-141 · Sử dụng mod
- [ ] FE-142 · Báo cáo năm

### M13 · Settings & Diagnostics

- [ ] FE-143 · Chung
- [ ] FE-144 · Giao diện
- [ ] FE-145 · Ngôn ngữ
- [ ] FE-146 · Lưu trữ
- [ ] FE-147 · ME3
- [ ] FE-148 · Backup
- [ ] FE-149 · Thông báo
- [ ] FE-150 · Log ứng dụng
- [ ] FE-151 · Xuất báo cáo lỗi
- [ ] FE-152 · Backup database
- [ ] FE-153 · Restore database
- [ ] FE-154 · Kiểm tra cập nhật
- [x] FE-155 · Game Definition

### M14 và M15 · V3.0

Cloud tùy chọn dùng ASP.NET Core, PostgreSQL và object storage. Đồng bộ theo thiết bị, giữ cả hai nhánh khi cùng sửa từ một backup. Chỉ thêm web dashboard và tài khoản khi có nhu cầu. Mở rộng IModLoader bằng adapter riêng cho từng hệ sinh thái như BepInEx hoặc SMAPI, kiểm thử độc lập. Không phụ thuộc backend để mở Library.

## 4. Đặc tả triển khai

### Phát hiện game và ME3

- Đọc thư viện Steam từ Registry, libraryfolders.vdf và appmanifest. Hỗ trợ nhiều ổ, nhận diện lại đường dẫn và phân biệt launcher với executable game. Định nghĩa JSON trong definitions/ chứa id, displayName, executables, loader, gameId, khả năng hỗ trợ. Mặc định saveIsolation=false.
- Lần đầu quét Steam → tìm ME3 → kiểm tra phiên bản → chọn profile để import. Cho phép bỏ qua ME3. Hiển thị chưa cài, sẵn sàng, sai đường dẫn, chưa hỗ trợ phiên bản, có cập nhật hoặc lỗi cấu hình.
- IModLoader dự kiến có DetectAsync, ValidateAsync, ImportAsync, ExportAsync và LaunchAsync. Tách Detector, VersionService, ProfileParser, ProfileGenerator, ProfileValidator, PathResolver, Launcher, LogReader, CompatibilityService. Ghi nhận mã thoát và lỗi có ngữ cảnh.
- [Cấu hình ME3](https://github.com/garyttierney/me3/blob/main/docs/configuration-reference.md) và [hướng dẫn profile](https://github.com/garyttierney/me3/blob/main/docs/user-guide/creating-mod-profiles.md) là điểm đối chiếu. Kiểm tra lại với phiên bản đã cài trước khi dùng. Ví dụ dưới là fixture minh họa, không phải profile Daybreak thực.

~~~toml
profileVersion = "v1"

[[supports]]
game = "nightreign"

[[packages]]
id = "demo"
path = 'mods/Demo'

[[natives]]
path = 'natives/Example.dll'
~~~

### Import, chỉnh sửa và xuất profile

1. Đọc TOML dưới dạng dữ liệu, kiểm tra version, game, package và native. Lưu cấu hình nguồn, checksum và các trường chưa có UI. Từ chối ghi nếu phiên bản chưa hỗ trợ hoặc có nguy cơ mất dữ liệu.
2. Tính đường dẫn từ thư mục chứa file nguồn. Preview file thiếu, trùng và DLL cần xác nhận. Reference Mode mặc định trỏ tới file có sẵn. Managed Mode sao chép vào kho riêng khi người dùng chọn. Không gỡ file nguồn khi xóa liên kết.
3. Mỗi profile ghim mod_version_id, bật/tắt theo component. UI thể hiện thứ tự, adapter dịch sang ràng buộc ME3 đã xác minh. Không tự suy ra mod thắng chỉ từ số thứ tự. Nếu profile trỏ vào một thư mục gộp, quản lý cả package đến khi có metadata tách mod.
4. Trước khi lưu, kiểm tra thay đổi bên ngoài. Nếu có, cho xem diff và chọn import lại hoặc giữ bản riêng. Snapshot chứa version mod, toggle, quy tắc nạp, TOML, launch, save và liên kết backup. Ghi ra file tạm, đọc lại để kiểm tra rồi mới thay bản quản lý.
5. Chuyển profile khi game đã đóng. Chọn bản cấu hình đã kiểm tra, không chép đè thư mục game. So sánh hai profile theo version, trạng thái, thành phần và thứ tự. Rollback cần đủ file của phiên bản trước.

### Cài mod và xung đột

Giải nén vào thư mục tạm có giới hạn kích thước và số file. Loại đường dẫn thoát thư mục, liên kết nguy hiểm và file ghi trùng ngoài dự kiến. Phân loại package asset, regulation, native DLL, mixed, file cấu hình hoặc chưa rõ. Xem trước trước khi lưu. Không tự chạy DLL mới. Cập nhật bằng phiên bản mới song song, backup trước khi chuyển profile.

Lập chỉ mục đường dẫn tương đối đã chuẩn hóa bằng Dictionary, trung bình O(n) chưa tính đọc byte. So checksum khi cần. File thiếu, ID trùng hoặc vòng dependency chặn launch. Hai regulation.bin khác nhau cần xử lý hoặc xác nhận rõ. Asset trùng cảnh báo, cùng nội dung chỉ thông báo. Xung đột logic giữa DLL có thể không phát hiện được. Không tự merge nhị phân.

### Launcher, save và tiến trình

- Chọn profile → khóa theo bản cài → kiểm tra game chưa chạy → validate game, loader và mod → sinh bản cấu hình → backup bắt buộc → gọi launcher. Vanilla dùng launcher gốc. Modded dùng ME3 theo cấu hình offline phù hợp.
- Ví dụ CLI trên Windows dùng đường dẫn minh họa.

~~~powershell
me3 launch --profile "D:\GameVaultStorage\Games\Nightreign\Profiles\Daybreak\profile.me3"
~~~

- Chờ process game có giới hạn thời gian, lưu PID và giờ bắt đầu. Launcher thoát sớm chưa kết thúc phiên. Ghi checkpoint 30–60 giây, loại thời gian sleep, mở ngoài app chưa rõ profile thì lưu Unknown. Đóng session đúng một lần, chờ save ổn định rồi backup.
- Mặc định backup trước và sau chơi, không backup giữa phiên. ZIP, SHA-256 cho archive và nội dung riêng, bỏ qua bản không đổi. Giữ 30 bản tự động mỗi profile, bảo vệ bản thủ công và bản khóa. Chỉ dọn sau khi xác minh bản mới. Không tính bản lỗi là điểm khôi phục.
- Manifest ghi backupId, profile, snapshot, thời gian UTC, game, loader, mod và version, loại backup, file tương đối, dung lượng và checksum. Xác định đúng tài khoản và file đích. Kiểm tra riêng savefile của ME3 và DLL quản lý save trước khi cho tách save. Không mặc định mỗi profile có save riêng.
- Restore save, profile hoặc cả hai. Chặn khi game chạy, kiểm tra cloud và cảnh báo khác phiên bản. Xác minh checksum, backup hiện trạng, giải nén staging, đối chiếu manifest, ghi nhật ký và thay thế có rollback. Kiểm tra lại trước khi hoàn tất. Phục hồi sau crash bằng nhật ký. Không tự chọn một bản khi cloud xung đột.
- Generic Host trong WPF điều phối GameProcessWorker, PlaySessionWorker, BackupQueueWorker, ModWatcherWorker, ProfileWatcherWorker và CleanupWorker. Gộp sự kiện lặp, tránh watcher tự kích hoạt lại và tránh hai job cùng sửa một save.

## 5. Kiến trúc và dữ liệu

| Project | Vai trò và công nghệ dự kiến |
|---|---|
| GameVault.Domain | Entity, value object, enum, sự kiện và quy tắc nghiệp vụ độc lập |
| GameVault.Application | Use case, DTO, abstraction, validation. Phụ thuộc Domain |
| GameVault.Infrastructure | EF Core SQLite, Steam scanner, FileSystemWatcher, Process, ZIP, SharpCompress, logging |
| GameVault.Integrations.ME3 | Adapter, Tomlyn, cấu hình và CLI. Cùng Infrastructure phụ thuộc Application và Domain |
| GameVault.Desktop | WPF, WPF UI, CommunityToolkit.Mvvm, DI, Generic Host, Serilog, LiveCharts2 |
| GameVault.UnitTests | xUnit cho Domain và Application, NSubstitute khi cần |
| GameVault.IntegrationTests | Kiểm tra adapter, file system, SQLite tạm và giả lập process |

Chỉ cài dependency khi triển khai chức năng tương ứng. Dùng Strategy cho scanner và backup, Adapter cho loader, snapshot cho lịch sử. Cấu trúc thật trong src/ và tests/ là điểm khởi đầu. Fixture tổng hợp ở tests/Fixtures/. Tài liệu mở rộng ở docs/. Installer dự kiến Inno Setup.

### Schema dự kiến gồm 32 bảng

| Nhóm | Bảng |
|---|---|
| Game (8) | games, platforms, game_installations, game_executables, genres, game_genres, collections, collection_games |
| Mod (7) | mod_loaders, mods, mod_versions, mod_components, mod_files, mod_dependencies, mod_conflict_rules |
| Profile (5) | game_profiles, profile_mods, profile_components, profile_snapshots, loader_configurations |
| Save (5) | save_locations, save_backups, backup_files, backup_policies, restore_histories |
| Khác (7) | play_sessions, launch_histories, character_builds, build_templates, screenshots, app_settings, activity_logs |

Khóa ID dùng TEXT, thời gian UTC dạng ISO 8601, cờ INTEGER 0/1, dung lượng theo byte. Bật foreign key. Tạo migration theo phase, tránh xóa dây chuyền snapshot và backup.

~~~mermaid
erDiagram
    GAMES ||--o{ GAME_INSTALLATIONS : has
    PLATFORMS ||--o{ GAME_INSTALLATIONS : hosts
    GAME_INSTALLATIONS ||--o{ GAME_PROFILES : supports
    MOD_LOADERS o|--o{ GAME_PROFILES : launches
    GAMES ||--o{ MODS : supports
    MODS ||--o{ MOD_VERSIONS : versions
    MOD_VERSIONS ||--o{ MOD_COMPONENTS : contains
    MOD_COMPONENTS ||--o{ MOD_FILES : includes
    GAME_PROFILES ||--o{ PROFILE_MODS : enables
    MOD_VERSIONS ||--o{ PROFILE_MODS : pins
    PROFILE_MODS ||--o{ PROFILE_COMPONENTS : configures
    MOD_COMPONENTS ||--o{ PROFILE_COMPONENTS : references
~~~

~~~mermaid
erDiagram
    GAME_PROFILES ||--o{ PROFILE_SNAPSHOTS : records
    GAME_PROFILES ||--o{ SAVE_LOCATIONS : uses
    GAME_PROFILES ||--o| BACKUP_POLICIES : defines
    GAME_PROFILES ||--o{ SAVE_BACKUPS : owns
    PROFILE_SNAPSHOTS o|--o{ SAVE_BACKUPS : links
    SAVE_BACKUPS ||--o{ BACKUP_FILES : contains
    SAVE_BACKUPS ||--o{ RESTORE_HISTORIES : restores
    GAME_INSTALLATIONS ||--o{ PLAY_SESSIONS : tracks
    GAME_PROFILES o|--o{ PLAY_SESSIONS : identifies
    GAME_PROFILES ||--o{ CHARACTER_BUILDS : stores
    SAVE_BACKUPS o|--o{ CHARACTER_BUILDS : links
~~~

| Bảng trọng tâm | Cột chính ngoài ID và quy tắc |
|---|---|
| game_profiles | installation_id, loader_id tùy chọn, profile_name, description, profile_type, management_mode, source_profile_path, generated_profile_path, is_default, is_enabled, created_at, updated_at. Tối đa một mặc định mỗi bản cài |
| mod_versions | mod_id, version_name, storage_path, storage_mode, archive_path, checksum, file_size, installed_at, notes |
| profile_mods | profile_id, mod_version_id, is_enabled, display_order, assigned_at. Unique trên cặp ID, chỉ bật một phiên bản của mỗi mod |
| profile_components | profile_mod_id, component_id, is_enabled, loader_entry_id, display_order, load_rules_json, extra_config_json. Component phải thuộc version đã chọn |
| profile_snapshots | profile_id, version_number, snapshot_json, original_toml, change_description, created_at. Unique theo profile và version |
| save_backups | profile_id, snapshot_id tùy chọn, version_number, backup_type, storage_path, checksum, content_checksum, original_size, compressed_size, is_locked, status, created_at |

### Lưu trữ

- %LOCALAPPDATA%/GameVault/ chứa Database/gamevault.db, Settings, Cache, Logs, Temp.
- Kho tự chọn có Games/<gameId>/Mods/<modId>/<versionId>/, Profiles/<profileId>/, Backups/<profileId>/, Builds/ và Screenshots/ bên trong từng game. Archives, Imports và Recovery nằm ở cấp kho. Dùng ID ổn định khi đổi tên.
- SQLite lưu metadata, file lớn để trên đĩa. Bản cài ứng dụng tách dữ liệu người dùng. Backup DB trước migration quan trọng, diễn tập phục hồi bằng bản sao.

## 6. Giao diện và kiểm thử chấp nhận

Sidebar gồm Home, Library, Mod Manager, Profiles, Save Vault, Builds, Statistics, Downloads, Activity, Settings. Nền #0B0D12, sidebar #10131A, surface #171B24, nhấn #8B5CF6, chữ #F8FAFC. Dùng chữ và biểu tượng kèm màu trạng thái.

- Game Details có banner, Play, profile, backup, trạng thái ME3, mod hoạt động, cảnh báo và lần chơi gần nhất.
- Mod Manager có toggle, tên, version, loại, thứ tự, trạng thái, panel file/dependency, Preview TOML và Apply.
- Save Vault có timeline, khóa, ngày, dung lượng, profile và xem trước restore. Không cho restore nhầm profile mà thiếu cảnh báo.
- Builds dùng template JSON cho thuộc tính, relic, ảnh và ghi chú. Ví dụ Sleeping Executor gắn với Daybreak. Statistics tổng hợp session theo ngày địa phương, tách phiên qua nửa đêm.

| ID | Tình huống | Kết quả cần đạt |
|---|---|---|
| TC-01 | Import hợp lệ | Đọc đủ package và DLL |
| TC-02 | TOML lỗi | Báo lỗi, file nguồn giữ nguyên |
| TC-03 | Path tương đối | Trỏ đúng mod sau khi đổi thư mục xuất |
| TC-04 | Trường lạ | Bảo toàn qua đọc–ghi–đọc |
| TC-05 | Tắt mod | Lần launch sau không nạp mod đó |
| TC-06 | Hai regulation.bin | Cảnh báo chỉ rõ hai nguồn |
| TC-07 | Thiếu DLL đang bật | Chặn launch |
| TC-08 | Chưa cài ME3 | Cho cấu hình hoặc dùng Library |
| TC-09 | Launch hai lần | Chỉ một phiên chạy |
| TC-10 | Ổ đầy khi backup | Save hiện tại nguyên vẹn, dừng launch nếu backup bắt buộc |
| TC-11 | Backup hỏng | Từ chối restore |
| TC-12 | Game đang chạy | Chặn restore |
| TC-13 | Crash giữa restore | Phục hồi được trạng thái trước |
| TC-14 | Update mod | Profile khác giữ phiên bản cũ |
| TC-15 | Xóa mod đang dùng | Cảnh báo các profile phụ thuộc, không làm mất file |
| TC-16 | Đổi profile | Đúng danh sách mod và trạng thái |
| TC-17 | Game crash | Đóng session một lần, ghi trạng thái phù hợp |
| TC-18 | Sleep | Không cộng thời gian ngủ |
| TC-19 | Save không đổi | Không tạo bản tự động trùng |
| TC-20 | Rollback profile | Xác minh đủ file và phiên bản trước khi áp dụng |
| TC-21 | Sửa TOML bên ngoài | Báo thay đổi trước khi ghi |
| TC-22 | Archive thoát thư mục | Từ chối, không ghi ra ngoài |
| TC-23 | Vanilla | Không gọi ME3 |
| TC-24 | Launcher thoát sớm | Vẫn theo dõi process game |
| TC-25 | Save khác môi trường | Cảnh báo trước restore |

TC-01 đến TC-04 đã được kiểm tra ở mức PoC với fixture tổng hợp qua luồng xuất bản sao. Chưa nghiệm thu luồng import hoàn chỉnh hoặc tương thích Daybreak.

## 7. Rủi ro và phát hành

| Rủi ro | Tác động | Kiểm soát |
|---|---|---|
| Đổi schema ME3, game cập nhật hoặc DLL không tương thích | Cao | Ghi phiên bản, fixture hồi quy, profile thử, rollback |
| Save bị ghi đè, Steam Cloud hoặc DLL cùng quản lý | Nghiêm trọng | Xác minh file đích, giữ cả hai bản, staging, nhật ký phục hồi |
| Di chuyển thư mục, file ngoài app bị sửa | Cao | Resolve path, watcher, so checksum trước khi ghi |
| Đầy ổ hoặc database lỗi | Cao | Kiểm tra dung lượng, retention, sao lưu DB và thử khôi phục |
| Nhận diện process sai | Vừa | Game Definition có phiên bản, log và thử launcher giả |
| Quá phạm vi | Cao | Hoàn thành luồng MVP trước tính năng V1.5 và V2 |

Tạo `feature/<module>/<task>` từ `dev` và mặc định giữ nhánh con ở local. Nếu nhánh con đã có trên origin, xóa nhánh remote sau khi xác minh `origin/dev` chứa commit mới nhất của nhánh đó. Giữ nguyên `main`. Chỉ phát hành ứng dụng sau khi có kết quả kiểm thử Windows, danh sách phiên bản được hỗ trợ, hướng dẫn backup và rollback. Không phân phối kèm game, save thật, mod hoặc binary ME3 trong scaffold.
