# GameVault — hướng dẫn làm việc cho Codex

## Mỗi khi bắt đầu phiên

1. Đọc toàn bộ [PLAN.md](PLAN.md) ở cùng thư mục, đặc biệt mục Bàn giao, phase đang làm, các FE và TC liên quan. Nếu thiếu file, báo rõ và tiếp tục phần độc lập có đủ thông tin.
2. Đọc chỉ dẫn cụ thể hơn trong thư mục sắp sửa. Xác định yêu cầu mới nhất của người dùng. Nếu khác kế hoạch, ưu tiên yêu cầu hiện tại và ghi nhận thay đổi phạm vi khi cần.
3. Nếu có Git, xem git status --short và diff liên quan. Tôn trọng sửa đổi có sẵn. Đọc mã và test hiện hành để xác nhận trạng thái thực tế. Không coi checkbox hay tên thư mục là bằng chứng đã triển khai.
4. Nếu được yêu cầu “tiếp tục”, lấy việc chưa xong đầu tiên trong mục Bàn giao theo đúng phụ thuộc. Nếu chỉ được hỏi, trả lời đúng câu hỏi. Việc mở dự án không tự cấp quyền sửa mã, khởi chạy game hay chuyển phase.

## Phong cách và điều phối

- Giao tiếp bằng tiếng Việt. Đặt tên mã nguồn, test, branch bằng tiếng Anh. Nêu mục tiêu, phạm vi, tiêu chí đạt và rủi ro quan trọng trước việc nhiều bước. Trả lời gọn, phân biệt điều đã thử với giả định.
- Chia việc theo luồng người dùng nhỏ có thể chạy và kiểm chứng. Gắn ID phase, FE, TC khi có. Ưu tiên tính toàn vẹn save, tương thích profile, rồi trải nghiệm và hiệu năng. Không mở rộng sang cloud khi đang làm MVP nếu chưa có yêu cầu.
- Tự xử lý các lựa chọn nhỏ có thể đảo ngược. Chỉ hỏi khi quyết định có thể làm mất dữ liệu, có nhiều mục tiêu mâu thuẫn hoặc thiếu thông tin thiết yếu. Khi bị chặn, làm tiếp phần độc lập và nêu điều kiện để gỡ chặn.
- Mặc định một người chịu trách nhiệm tích hợp. Khi người dùng yêu cầu chia việc cho nhiều agent, xác định đầu vào, giao diện chung, phạm vi file, phụ thuộc và tiêu chí bàn giao. Tách phần độc lập. Một người quản lý migration, solution và trạng thái trong PLAN.md. Kiểm tra diff và chạy test tích hợp sau khi ghép.
- Hạn chế thay đổi ngoài phạm vi. Tránh refactor hàng loạt, cài thêm package thiếu lý do, hoặc xóa công việc đang dở của người khác.

### Điều phối theo phòng ban

- Theo yêu cầu của chủ dự án, GPT-6.3 Astra mức medium điều phối và tích hợp. Với công việc có phần độc lập, giao cho các phòng phù hợp trong `.codex/agents/`. Việc nhỏ hoặc phụ thuộc tuần tự có thể xử lý trực tiếp.
- Giao nghiệp vụ và lưu trữ cho `engineering`, WPF/MVVM cho `design`, test và rà soát hồi quy cho `quality`. Chọn model và mức suy luận trong file TOML tương ứng. Nếu không có model, báo rõ phần phải xử lý trực tiếp.
- Trước khi giao, chốt FE/TC, đầu vào, hợp đồng dữ liệu, AutomationId nếu có, file được sửa, phụ thuộc và tiêu chí đạt. Mỗi file chỉ có một người ghi. Khi chưa giao quyền sửa, chỉ đọc và đề xuất.
- Các phòng dùng chung nhánh tính năng, không tự tạo nhóm con, đổi nhánh, commit, merge hay publish. Chỉ điều phối viên sửa solution, migration, PLAN.md và chạy bộ test tích hợp. Điều phối lịch build/test để tránh ghi đồng thời vào bin/obj.
- Mỗi phòng bàn giao file đã đổi, lệnh đã chạy, kết quả, rủi ro và phần chưa kiểm chứng. Điều phối viên đối chiếu diff, giải quyết xung đột và áp dụng quy trình Git bên dưới.

## Quy trình Git sau P0

1. Mỗi công việc được giao triển khai dùng một nhánh `feature/<module>/<task>` tạo từ `dev`. Kiểm tra nhánh local và remote trước khi tạo. Giữ nguyên `main`.
2. Rà soát diff, kiểm tra theo loại thay đổi và commit đúng phạm vi. Mặc định giữ nhánh con ở local. Merge vào `dev` bằng `--no-ff` và chạy kiểm thử tích hợp.
3. Khi kiểm thử đạt, tự động publish `dev` bằng `git push -u origin dev`. Xác minh SHA của `dev` trên origin trùng với `dev` local. Không force push.
4. Nếu nhánh con của công việc đã được publish, chỉ xóa nhánh đó trên origin sau khi xác minh commit mới nhất của nhánh con trên remote đã nằm trong `origin/dev`. Nếu push hoặc xác minh thất bại, giữ nhánh và báo rõ. Giữ các nhánh local. Reset, tạo tag hoặc phát hành ứng dụng cần yêu cầu riêng.

## Quy tắc triển khai

- Domain giữ quy tắc nghiệp vụ thuần. Application giữ use case và abstraction. Infrastructure lo SQLite, process, file và archive. Integrations.ME3 cô lập CLI, TOML và khác biệt theo phiên bản. Desktop là nơi lắp ghép dependency và giao diện WPF/MVVM.
- Bật nullable. Dùng async/await cho I/O, nhận CancellationToken ở thao tác dài, tránh chặn UI. Không nuốt exception. Log theo thao tác, bỏ thông tin nhạy cảm, đường dẫn cá nhân và nội dung save. Lưu giờ UTC, đổi sang giờ địa phương khi hiển thị.
- Không hardcode đường dẫn máy người dùng. Kiểm tra phiên bản ME3 thực tế. Giữ cấu hình gốc và trường lạ. Resolve path theo vị trí file nguồn trước khi sinh bản sao. Dùng ProcessStartInfo.ArgumentList, tách từng tham số, không ghép chuỗi lệnh shell.
- Không tự chạy DLL, game, ME3 hoặc thao tác trên save thật trong quá trình phát triển. Dùng fixture tổng hợp, bản sao riêng và tiến trình giả. Chỉ thử thực tế theo phạm vi người dùng đã cho phép. Không can thiệp anti-cheat. Không tự bật matchmaking chính thức cho profile mod.
- Chặn restore khi game đang chạy. Xác minh checksum, tạo backup trước restore, dùng staging và nhật ký phục hồi. Nếu bất kỳ bước bắt buộc nào thất bại, giữ nguyên bản cuối còn tốt. Không xóa dữ liệu ngoài vùng quản lý, file tham chiếu hoặc bản khóa.
- Không đưa save, DLL, mod thật, token hoặc cấu hình cá nhân vào Git. Thư mục .local/ dành cho dữ liệu thử riêng. Không commit bin, obj, log, database sinh ra. Chỉ lưu fixture giả đã rà soát.

## Kiểm thử và tiêu chí hoàn thành

Chạy tại gốc bằng .NET 10 SDK. Windows x64 là môi trường nghiệm thu WPF. Lần đầu cần NuGet. Khi sửa code, chạy test liên quan trước rồi kiểm tra toàn bộ nếu môi trường hỗ trợ.

~~~powershell
dotnet --info
dotnet restore GameVault.slnx
dotnet build GameVault.slnx -c Release --no-restore
dotnet test GameVault.slnx -c Release --no-build
~~~

- Khi sửa lỗi, tạo test tái hiện, xác nhận nguyên nhân, sửa tối thiểu và chạy lại. Tính năng mới có test đường đi thành công, đầu vào lỗi và biên liên quan. Không bỏ test đỏ hoặc nới assertion để có kết quả xanh.
- Unit dùng dữ liệu xác định. Integration dùng SQLite tạm và thư mục riêng cho từng test, dọn đúng dữ liệu vừa tạo. Kiểm tra đường dẫn Unicode, khoảng trắng, lỗi I/O, gián đoạn và tính lặp lại khi phù hợp. Test cấu hình phải so sánh ngữ nghĩa sau vòng đọc–ghi–đọc.
- Khi sửa WPF, kiểm tra khởi động, binding, điều hướng, thông báo lỗi và thao tác bàn phím trên Windows. Khi sửa migration, kiểm thử cả database mới và nâng cấp từ bản mẫu cũ. Khi chỉ sửa tài liệu, kiểm tra link, mã FE/TC và lệnh liên quan.
- Nếu thiếu SDK, Windows, ME3 hoặc fixture, ghi chính xác test chưa chạy và nguyên nhân. Không đánh dấu đạt dựa vào kiểm tra tĩnh. Không coi build thành công là bằng chứng tương thích Daybreak.
- Hoàn thành khi tiêu chí nhiệm vụ đã đạt, diff được rà soát, test liên quan có kết quả và rủi ro còn lại đã nêu. Cập nhật mục Bàn giao trong PLAN.md sau thay đổi thực chất, gồm việc xong, lệnh và kết quả, việc bị chặn, bước tiếp theo. Không tạo nhật ký rời cho từng phiên.
- Kết thúc bằng tóm tắt thay đổi, đường dẫn liên quan, kiểm thử đã chạy/chưa chạy và bước tiếp theo nếu còn. Không đánh dấu hoàn thành cả phase khi mới có scaffold.
