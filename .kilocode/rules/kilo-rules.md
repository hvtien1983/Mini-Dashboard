# Quy tắc dự án Mini-Dashboard (WPF .NET 8)

Đặt file này tại `.kilocode/rules/mini-dashboard.md` trong repo.

## Cách làm việc

- Trả lời bằng tiếng Việt, ngắn gọn. Không in lại code đã ghi vào file.
- Mỗi lần chỉ làm ĐÚNG MỘT "Bước xxxx" trong prompt. Không làm trước bước sau, không "tiện thể" refactor.
- Chỉ tạo/sửa các file được liệt kê trong bước. Cần đụng file khác thì DỪNG và hỏi.
- Không chạy `git commit`, `git push`, `git checkout`, `git reset`.
- Không cài công cụ toàn cục (`dotnet tool install -g`...). Không chạy `dotnet run` (ứng dụng GUI sẽ treo terminal).
- Sau khi sửa: chạy `dotnet build` ở thư mục chứa `MiniDashboard.csproj`, phải 0 error.
- Nếu build lỗi: tự sửa tối đa 2 lần, chỉ trong phạm vi file của bước. Vẫn lỗi thì báo nguyên văn lỗi và DỪNG, không được báo "đã xong".
- Kết thúc bước: trả lời đúng một dòng `Bước xxxx đã xong giờ đợi prompt bước yyyy` (xxxx, yyyy lấy từ prompt).
- Chỉ đọc `ARCHITECTURE.md` khi bước yêu cầu, và chỉ đọc đúng mục được chỉ định.

## Quy ước code

- C# 12, `Nullable` bật, file-scoped namespace; namespace = `MiniDashboard.<Thư mục>`.
- MVVM với CommunityToolkit.Mvvm (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`). Không đặt logic nghiệp vụ trong code-behind.
- Màu/brush lấy từ `DynamicResource` trong `Themes/DarkTheme.xaml`, không hard-code màu trong XAML.
- Entity DB kế thừa `EntityBase` (Id Guid, CreatedAtUtc, UpdatedAtUtc, DeletedAtUtc xóa mềm). Mọi thời gian lưu DB là UTC.
- Không đổi tên, không xóa file hiện có nếu bước không yêu cầu.
