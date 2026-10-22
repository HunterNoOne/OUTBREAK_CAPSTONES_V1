# OUTBREAK

**GAME DESIGN DOCUMENT**

**Phiên bản 7.1 - bản chi tiết để báo cáo giảng viên**

**Nền tảng:** Windows PC | **Thể loại:** multiplayer bất đối xứng góc nhìn thứ nhất **Nhóm:** Lê Đức Triệu, Nguyễn Đình Phúc, Nguyễn Tiến Đạt, Nguyễn Anh Khoa **Học phần:** Đồ án tốt nghiệp SU26SE490 - Trường Đại học FPT

**Ngày:** 15/10/2026

**Phạm vi tài liệu.** Đây là thiết kế mục tiêu của một trận OUTBREAK. Tính năng có trong mã nguồn chưa đồng nghĩa với việc đã hoạt động trong bản build. Phụ lục B phân biệt phần đã có mã, phần cần tích hợp vào scene và phần mới đề xuất. Các thông số là giá trị để thử nghiệm, chưa phải kết quả cân bằng đã đo.

**History of changes**

| **Phiên bản** | **Ngày** | **Thay đổi** |
| --- | --- | --- |
| 7.1.1 | 20/10/2026 | Bổ sung đầy đủ mục 6.4 Items theo 5 phân hệ; ma trận phân quyền vai; nguyên tắc Host-authoritative + anti-softlock; khóa ItemId item_vaccine_ultra làm objective duy nhất. |
| --- | --- | --- |
| 7.1 | 15/10/2026 | Mở rộng đặc tả từng giai đoạn, nhiệm vụ, vai, vật phẩm, HUD, dữ liệu, kiểm thử và ví dụ trận; cập nhật mục lục theo PDF. |
| --- | --- | --- |
| 7.0 | 15/10/2026 | Biên tập theo khung GDD chính thức; loại nội dung đánh dấu đỏ; làm rõ nội dung vàng; đối chiếu Git và tách thiết kế với trạng thái triển khai. |
| --- | --- | --- |
| 6.1 | 15/10/2026 | Bản OUTBREAK trước khi biên tập. |
| --- | --- | --- |

**Table of Contents**

1.  [Concept overview](#_heading=h.lfqg1f692km1) [4](#_heading=h.lfqg1f692km1)
    1.  [Global objective](#_heading=h.lfqg1f692km1) [4](#_heading=h.lfqg1f692km1)
    2.  [Local objective](#_heading=h.lfqg1f692km1) [4](#_heading=h.lfqg1f692km1)
    3.  [Target audience and platform](#_heading=h.x5gp43ezxgxj) [5](#_heading=h.x5gp43ezxgxj)
    4.  [Additional documents and info](#_heading=h.x5gp43ezxgxj) [5](#_heading=h.x5gp43ezxgxj)
    5.  [Setting and design pillars](#_heading=h.x5gp43ezxgxj) [5](#_heading=h.x5gp43ezxgxj)
    6.  [Educational intent](#_heading=h.x5gp43ezxgxj) [5](#_heading=h.x5gp43ezxgxj)
2.  [In-game resources](#_heading=h.7spnexu1ajl2) [6](#_heading=h.7spnexu1ajl2)
    1.  [Resource lifecycle](#_heading=h.7spnexu1ajl2) [6](#_heading=h.7spnexu1ajl2)
    2.  [Balance values to verify](#_heading=h.tf9najduol23) [7](#_heading=h.tf9najduol23)
3.  [Combat modes](#_heading=h.tf9najduol23) [7](#_heading=h.tf9najduol23)
    1.  [Types and victory rules](#_heading=h.tf9najduol23) [7](#_heading=h.tf9najduol23)
    2.  [Teams and roles](#_heading=h.tf9najduol23) [7](#_heading=h.tf9najduol23)
    3.  [Pre-match and hints](#_heading=h.bxzo7juc78gz) [8](#_heading=h.bxzo7juc78gz)
4.  [Game sections](#_heading=h.bxzo7juc78gz) [8](#_heading=h.bxzo7juc78gz)
    1.  [Match flow](#_heading=h.bxzo7juc78gz) [8](#_heading=h.bxzo7juc78gz)
    2.  [Tasks and validation](#_heading=h.vd9wewry9l7b) [9](#_heading=h.vd9wewry9l7b)
        1.  [Máy phát và tủ điện](#_heading=h.8evr64oy3cjf) [10](#_heading=h.8evr64oy3cjf)
        2.  [Cửa Kho Mật](#_heading=h.8evr64oy3cjf) [10](#_heading=h.8evr64oy3cjf)
        3.  [Trạm pha chế](#_heading=h.8evr64oy3cjf) [10](#_heading=h.8evr64oy3cjf)
        4.  [Vùng sơ tán](#_heading=h.8evr64oy3cjf) [10](#_heading=h.8evr64oy3cjf)
    3.  [Multiplayer and disconnection](#_heading=h.qxv13u9t9ct5) [11](#_heading=h.qxv13u9t9ct5)
5.  [Rewards](#_heading=h.qxv13u9t9ct5) [11](#_heading=h.qxv13u9t9ct5)
    1.  [Progress feedback inside a match](#_heading=h.qxv13u9t9ct5) [11](#_heading=h.qxv13u9t9ct5)
    2.  [Result screen](#_heading=h.e5nrnpz6eo7e) [12](#_heading=h.e5nrnpz6eo7e)
6.  [Roles, abilities and items](#_heading=h.e5nrnpz6eo7e) [12](#_heading=h.e5nrnpz6eo7e)
    1.  [Survivor](#_heading=h.e5nrnpz6eo7e) [12](#_heading=h.e5nrnpz6eo7e)
    2.  [DCA](#_heading=h.e5nrnpz6eo7e) [12](#_heading=h.e5nrnpz6eo7e)
    3.  [Infected](#_heading=h.ervvznk7sofg) [13](#_heading=h.ervvznk7sofg)
    4.  [Items](#_heading=h.ervvznk7sofg) [13](#_heading=h.ervvznk7sofg)
7.  [Maps](#_heading=h.ystzuhldodcy) [14](#_heading=h.ystzuhldodcy)
    1.  [Functional zones](#_heading=h.apzct41pgqwf) [15](#_heading=h.apzct41pgqwf)
    2.  [Routing and fairness](#_heading=h.apzct41pgqwf) [15](#_heading=h.apzct41pgqwf)
    3.  [Variability](#_heading=h.apzct41pgqwf) [15](#_heading=h.apzct41pgqwf)
8.  [Tutorial](#_heading=h.apzct41pgqwf) [15](#_heading=h.apzct41pgqwf)
    1.  [First-session flow](#_heading=h.tae0a81ya40i) [16](#_heading=h.tae0a81ya40i)
    2.  [Role-specific hints](#_heading=h.tae0a81ya40i) [16](#_heading=h.tae0a81ya40i)
9.  [Profile](#_heading=h.tae0a81ya40i) [16](#_heading=h.tae0a81ya40i)
    1.  [Fields and privacy](#_heading=h.tae0a81ya40i) [16](#_heading=h.tae0a81ya40i)
10. [Push notifications](#_heading=h.tae0a81ya40i) [16](#_heading=h.tae0a81ya40i)
11. [Social support](#_heading=h.g3sm0mmcxr4u) [17](#_heading=h.g3sm0mmcxr4u)
12. [In-app purchases](#_heading=h.g3sm0mmcxr4u) [17](#_heading=h.g3sm0mmcxr4u)
13. [HUD and action phase](#_heading=h.g3sm0mmcxr4u) [17](#_heading=h.g3sm0mmcxr4u)
    1.  [Controls](#_heading=h.g3sm0mmcxr4u) [17](#_heading=h.g3sm0mmcxr4u)
    2.  [Readability and feedback](#_heading=h.g3sm0mmcxr4u) [17](#_heading=h.g3sm0mmcxr4u)
    3.  [Screen flow and outcomes](#_heading=h.y3c1fkgcrq28) [18](#_heading=h.y3c1fkgcrq28)
    4.  [Incapacitation and pause](#_heading=h.y3c1fkgcrq28) [18](#_heading=h.y3c1fkgcrq28)
14. [Administration tools](#_heading=h.y3c1fkgcrq28) [18](#_heading=h.y3c1fkgcrq28)
15. [Development cheats](#_heading=h.y3c1fkgcrq28) [18](#_heading=h.y3c1fkgcrq28)
16. [Studio Connect](#_heading=h.y3c1fkgcrq28) [18](#_heading=h.y3c1fkgcrq28)
17. [Save data](#_heading=h.su2u05v73rc2) [19](#_heading=h.su2u05v73rc2)
    1.  [Data ownership](#_heading=h.su2u05v73rc2) [19](#_heading=h.su2u05v73rc2)
18. [AI and balancing](#_heading=h.su2u05v73rc2) [19](#_heading=h.su2u05v73rc2)
    1.  [Optional NPC behavior](#_heading=h.su2u05v73rc2) [19](#_heading=h.su2u05v73rc2)
    2.  [Balancing method](#_heading=h.u9wrltrgfscr) [20](#_heading=h.u9wrltrgfscr)
    3.  [Gemini and question quality](#_heading=h.u9wrltrgfscr) [20](#_heading=h.u9wrltrgfscr)
19. [New version screen](#_heading=h.u9wrltrgfscr) [20](#_heading=h.u9wrltrgfscr)
20. [Premium version](#_heading=h.u9wrltrgfscr) [20](#_heading=h.u9wrltrgfscr)

[Appendix A - Evaluation plan](#_heading=h.u9wrltrgfscr) [20](#_heading=h.u9wrltrgfscr)

- 1.  [Playtest questions](#_heading=h.wbufyh8pobhd) [21](#_heading=h.wbufyh8pobhd)
    2.  [Reporting results honestly](#_heading=h.wbufyh8pobhd) [21](#_heading=h.wbufyh8pobhd)

[Appendix B - Implementation status and acceptance criteria](#_heading=h.wbufyh8pobhd) [21](#_heading=h.wbufyh8pobhd)

- 1.  [Definition of done for the report build](#_heading=h.d4reqbn24bry) [22](#_heading=h.d4reqbn24bry)

[Appendix C - Submission checklist](#_heading=h.d4reqbn24bry) [22](#_heading=h.d4reqbn24bry)

[Appendix D - Example match for presentation](#_heading=h.d4reqbn24bry) [22](#_heading=h.d4reqbn24bry)

[Appendix E - Terms and document consistency](#_heading=h.ff04ed1rttc6) [23](#_heading=h.ff04ed1rttc6)

# Concept overview

OUTBREAK là trò chơi nhiều người bất đối xứng trong một cơ sở nghiên cứu giả tưởng đang bị phong tỏa. Đội **Ngăn Dịch** gồm Survivor và DCA phải khôi phục hệ thống, tìm công thức, tạo Mẫu Vaccine Gốc và đưa mẫu đến điểm chuyển giao. Đội **Dịch Bệnh** gồm Infected tìm cách ngăn họ trước khi hết giờ.

**Vòng chơi chính:** vào phòng → nhận vai → hoàn thành ba giai đoạn nhiệm vụ → chuyển mẫu tại điểm sơ tán → xem kết quả. Mỗi giai đoạn mở nhiệm vụ mới và tạo thêm cơ hội cho Infected gây sức ép. Một trận mục tiêu kéo dài tối đa 15 phút sau phần giới thiệu vai.

Người chơi không chỉ giải từng nhiệm vụ độc lập. Khi Survivor dừng lại ở bảng điện hoặc trạm pha chế, họ dễ bị Infected phát hiện; người khác phải quan sát hành lang, đưa vật phẩm hoặc cứu đồng đội. DCA có nhiều thông tin từ camera và bản đồ nhưng phải truyền đạt ngắn gọn để cả đội hành động. Infected quan sát mục tiêu hiện tại để chọn săn người đi lẻ hay giữ vị trí trọng yếu. Những lựa chọn này tạo ra nhịp **chuẩn bị → thực hiện → bị cản trở → ứng biến** trong mỗi giai đoạn.

| **Trụ cột** | **Quy tắc thiết kế** | **Ví dụ trong trận** |
| --- | --- | --- |
| Phối hợp có trách nhiệm | Nhiệm vụ quan trọng cần ít nhất hai người hỗ trợ theo những cách khác nhau | Một Survivor nhập mã ở cửa, DCA quan sát gợi ý và đọc mã |
| --- | --- | --- |
| Thông tin là nguồn lực | Mỗi vai nhìn thấy một phần tình hình và phải trao đổi | Camera báo đường đi an toàn, Survivor phản hồi tình trạng tại hiện trường |
| --- | --- | --- |
| Áp lực tăng theo tiến độ | Đội Ngăn Dịch tiến gần mục tiêu thì khu vực cần bảo vệ cũng dễ dự đoán hơn | Khi mở Kho Mật, Infected biết đội sẽ hướng tới trạm pha chế |
| --- | --- | --- |
| Kết quả rõ ràng | Trận chỉ kết thúc bởi điều kiện được công bố trên HUD và màn kết quả | Hoàn tất chuyển mẫu, hết thời gian hoặc không còn Survivor hoạt động |
| --- | --- | --- |

## Global objective

- **Ngăn Dịch thắng** khi người mang Mẫu Vaccine Gốc hoàn tất tiến độ chuyển giao tại vùng sơ tán.
- **Dịch Bệnh thắng** khi không còn Survivor nào có thể tiếp tục nhiệm vụ hoặc khi hết thời gian theo luật ở mục 3.1.

Đích đến của trận là **chuyển mẫu**, không yêu cầu tất cả người chơi cùng thoát. Vì thế đội Ngăn Dịch có thể phân công một người mang mẫu, một người mở đường và DCA cung cấp thông tin. Ngược lại, Infected có thể chọn tấn công người mang mẫu hoặc kéo thời gian bằng cách kiểm soát lối đến vùng sơ tán.

## Local objective

| **Vai** | **Việc người chơi làm thường xuyên** | **Đóng góp cho đội** |
| --- | --- | --- |
| Survivor | Tìm vật phẩm, giải nhiệm vụ, cứu đồng đội, mang mẫu | Đẩy tiến độ từng giai đoạn |
| --- | --- | --- |
| DCA | Theo dõi camera và bản đồ, thông báo vị trí, điều khiển cửa | Cung cấp thông tin và hỗ trợ đường đi |
| --- | --- | --- |
| Infected | Theo dấu, phục kích, gây trạng thái bệnh, cản nhiệm vụ | Kéo chậm đội Ngăn Dịch và làm họ mất người |
| --- | --- | --- |

**Ví dụ 45 giây chơi ở giai đoạn 2:** DCA nhìn thấy hoạt động ở hành lang phía Đông và thông báo cho đội. Một Survivor tiếp tục xử lý cửa, Survivor còn lại đổi đường tới trạm y tế. Infected mất lợi thế phục kích ở cửa nên chuyển sang đuổi người tách nhóm. Ví dụ này cho thấy cùng một tín hiệu được ba vai dùng để đưa ra quyết định khác nhau.

## Target audience and platform

| **Mục** | **Thiết kế** |
| --- | --- |
| Người chơi | Nhóm 4–6 người thích phối hợp và đối kháng bất đối xứng |
| --- | --- |
| Nền tảng | Windows PC, bàn phím và chuột |
| --- | --- |
| Kết nối | Phòng chơi trực tuyến do host điều phối bằng Photon Fusion |
| --- | --- |
| Thời lượng | Mục tiêu 10–15 phút/trận; cần xác nhận bằng playtest |
| --- | --- |
| Bối cảnh học tập | Tình huống giả tưởng dùng để gợi thảo luận về phối hợp và truyền đạt thông tin khi ứng phó dịch |
| --- | --- |

Trận cần được hiểu ngay cả với người mới: màn đầu chỉ giới thiệu mục tiêu vai, HUD luôn hiện mục tiêu hiện tại, các điểm tương tác cho biết vì sao đang khóa, và màn cuối nêu nguyên nhân thắng hoặc thua. Các thuật ngữ trong giao diện dùng nhất quán: **giai đoạn**, **nhiệm vụ**, **Mẫu Vaccine Gốc**, **vùng sơ tán**, **chuyển hóa**. Nhóm nên giữ cùng thuật ngữ ở GDD, SRS, UI và lời thuyết trình.

## Additional documents and info

- FPS_GDD_Template.pdf: khung trình bày chính thức, tham khảo **cấu trúc và cách đặc tả**, không sao chép cơ chế FPS di động, cửa hàng hay hệ thống xếp hạng.
- Docs/GAMEPLAY_V6_CHIEN_DICH_VACCINE.md: thiết kế nội bộ trước đây; các số liệu và trạng thái triển khai cần kiểm tra lại với bản build.
- OUTBREAK_GDD_doi_chieu_git.md: bằng chứng Git, các quyết định còn mở và thứ tự triển khai.
- Cần bổ sung trước khi nộp: sơ đồ map, ảnh HUD ba vai, ảnh lobby, sơ đồ vòng chơi và bảng thông số cân bằng đã đo.

Tài liệu tham chiếu trong mục này chỉ được dùng theo đúng vai trò. GDD mô tả **người chơi thấy gì và luật vận hành ra sao**; SRS mô tả yêu cầu chức năng và dữ liệu; bảng cân bằng ghi các giá trị chỉnh được; ảnh từ build chứng minh phần đã hoàn thành. Nếu hai tài liệu mâu thuẫn, nhóm cần sửa cả hai trước khi gửi giảng viên.

## Setting and design pillars

Một sự cố tại cơ sở nghiên cứu làm hệ thống điện, giám sát và lưu trữ mẫu ngừng hoạt động. Tài liệu công thức bị tách thành nhiều phần; người chơi phải nối lại tiến trình làm việc trong khi Infected săn đuổi. **Ba trụ cột thiết kế** là nhiệm vụ phối hợp có áp lực thời gian, thông tin không đồng đều giữa các vai, và một kết cục chung được quyết định bằng hành động của cả đội.

**Diễn tiến kể chuyện bằng hành động:** đầu trận, khu vực thiếu điện và đội phải khôi phục các hệ thống cơ bản. Khi khu nghiên cứu hoạt động lại, đội có thông tin để mở Kho Mật. Công thức dẫn họ tới trạm pha chế, nơi Infected dễ đoán vị trí và tăng sức ép. Phút cuối, mục tiêu chuyển từ làm nhiệm vụ tĩnh sang bảo vệ người mang mẫu trên đường tới vùng sơ tán. Như vậy mỗi giai đoạn đổi cả địa điểm, thông tin và dạng rủi ro; người chơi không cần đọc một đoạn cốt truyện dài.

## Educational intent

Trò chơi chỉ mô phỏng ở mức khái niệm: phát hiện nguy cơ, truyền tin, hỗ trợ người gặp nạn và kiểm soát lối ra. Cơ chế pha mẫu và thời gian một trận là hư cấu; tài liệu không dùng chúng làm mô tả quy trình y tế ngoài đời. Phần học tập đo bằng câu hỏi trước/sau nếu nhóm hoàn thiện luồng quiz và phương pháp đánh giá ở Phụ lục A. Không khẳng định trò chơi đã nâng cao nhận thức khi chưa có dữ liệu thử nghiệm.

| **Hành động người chơi** | **Phản hồi trong game** | **Câu hỏi có thể thảo luận sau trận** |
| --- | --- | --- |
| DCA báo đường đi hoặc điểm nguy hiểm | Đội đổi lộ trình và giảm nguy cơ bị phục kích | Thông tin đúng lúc giúp tập thể ra quyết định như thế nào? |
| --- | --- | --- |

| **Hành động người chơi** | **Phản hồi trong game** | **Câu hỏi có thể thảo luận sau trận** |
| --- | --- | --- |
| Survivor cứu người đang gục | Đội giữ được nhân lực để hoàn thành nhiệm vụ | Vì sao hỗ trợ sớm thay đổi kết quả chung? |
| --- | --- | --- |
| Nhóm tập trung bảo vệ mẫu | Tiến độ chuyển giao tăng cho tới lúc hoàn tất | Khi nguồn lực ít, đội nên ưu tiên mục tiêu chung ra sao? |
| --- | --- | --- |

Các câu hỏi này là gợi ý sư phạm, không phải khẳng định y khoa. Ngân hàng quiz cần được người phụ trách nội dung kiểm duyệt và ghi nguồn riêng trước khi dùng để đánh giá.

# In-game resources

Tài nguyên chính nằm trong trận, không có kinh tế mua bán. Mỗi chỉ số phải có nguồn tăng, cách giảm và tác động nhìn thấy được trên HUD.

| **Tài nguyên** | **Vai** | **Công dụng** | **Trạng thái thiết kế** |
| --- | --- | --- | --- |
| Thể lực | Các vai có di chuyển | Giới hạn chạy hoặc hành động liên tục | Đã có mã, cần kiểm tra thông số trong build |
| --- | --- | --- | --- |
| Sức khỏe và trạng thái bệnh | Survivor/DCA | Quyết định khả năng tiếp tục nhiệm vụ và tốc độ tương tác | Đã có mã; không đổi tên thành một thanh phơi nhiễm 0–100% duy nhất khi code chưa làm vậy |
| --- | --- | --- | --- |
| Điểm tiến hóa | Infected | Mở các cấp và lựa chọn kỹ năng | Đã có mã; mốc 60/150/260 cần cân bằng |
| --- | --- | --- | --- |
| Nhiên liệu, phiếu công thức, mẫu | Ngăn Dịch | Phục vụ giai đoạn nhiệm vụ và sơ tán | Có hệ vật phẩm; cách sinh và ràng buộc từng scene cần kiểm tra |
| --- | --- | --- | --- |

## Resource lifecycle

| **Nhóm** | **Bắt đầu trận** | **Thay đổi bởi** | **Kết thúc trận** |
| --- | --- | --- | --- |
| Thể lực | Giá trị theo prefab vai | Chạy, kỹ năng, hồi tự nhiên, hiệu ứng bệnh | Không mang sang trận sau |
| --- | --- | --- | --- |
| Sức khỏe/trạng thái bệnh | Trạng thái bình thường theo prefab | Tấn công, vùng ảnh hưởng, cứu chữa | Không mang sang trận sau |
| --- | --- | --- | --- |
| Điểm tiến hóa | Infected bắt đầu ở cấp đầu | Hành động chiến đấu và phần thưởng giai đoạn nếu cấu hình | Đặt lại; không phải XP tài khoản |
| --- | --- | --- | --- |
| Vật phẩm nhiệm vụ | Sinh hoặc đặt theo scene | Nhặt, dùng vào task, rơi khi gục nếu luật cho phép | Xóa theo phiên trận |
| --- | --- | --- | --- |

**Quy tắc hiển thị:** người chơi phải thấy giá trị và xu hướng của tài nguyên có thể quyết định hành động ngay lúc đó. Ví dụ, người mang mẫu cần thấy mình còn giữ mẫu hay không; Infected cần thấy điểm còn thiếu tới cấp tiếp theo; Survivor cần thấy trạng thái khiến tương tác chậm. Số liệu kỹ thuật như ID item, thời gian đồng bộ và mã lỗi API không đưa lên HUD trận.

## Balance values to verify

| **Thông số khởi điểm** | **Giá trị trong thiết kế** | **Cách kiểm chứng** |
| --- | --- | --- |
| Thời gian trận | 900 giây sau briefing | Đồng hồ host và client lệch dưới mức người chơi nhận thấy |
| --- | --- | --- |
| Giữ vùng sơ tán | 20 giây khi có người mang mẫu hợp lệ | Đo trong build với một người đứng trong vùng |
| --- | --- | --- |
| Tiến độ giảm khi vùng trống | Theo cấu hình extractionDecayPerSecond | Rời vùng 5 giây, trở lại và kiểm tra thanh |
| --- | --- | --- |
| Mốc tiến hóa | 60 / 150 / 260 điểm | So Inspector, code và HUD ở ba ngưỡng |
| --- | --- | --- |

Giá trị trong bảng chỉ là mốc bắt đầu để chạy thử. Sau mỗi đợt playtest, nhóm ghi **giá trị cũ → số trận đo → giá trị mới → lý do** trong bảng cân bằng. Tránh đổi cùng lúc quá nhiều biến vì sẽ không biết yếu tố nào làm trận tốt hơn.

# Combat modes

## Types and victory rules

**Chiến Dịch Vaccine** là chế độ mục tiêu theo thời gian duy nhất của bản báo cáo. Sau phần giới thiệu vai, đồng hồ 15:00 chạy trong ba giai đoạn và pha sơ tán. Ngăn Dịch thắng khi đủ tiến độ tại vùng chuyển giao với mẫu hợp lệ. Dịch Bệnh thắng nếu toàn bộ Survivor không thể tiếp tục, hoặc đồng hồ hết trước khi hoàn tất chuyển giao.

| **Tình huống** | **Trạng thái trận mong muốn** | **Dữ liệu cần hiện ở màn kết quả** |
| --- | --- | --- |
| Mẫu hợp lệ đủ thời gian trong vùng | Ngăn Dịch thắng | Người hoàn tất chuyển mẫu, thời gian còn lại |
| --- | --- | --- |
| Toàn bộ Survivor cùng gục hoặc chuyển hóa | Dịch Bệnh thắng | Số Survivor ban đầu, số đã chuyển hóa, thời điểm kết thúc |
| --- | --- | --- |
| Hết 15 phút trước khi hoàn tất | Dịch Bệnh thắng hoặc chuyển sang hiệp phụ theo luật dưới | Tiến độ sơ tán lúc hết giờ và lý do cuối cùng |
| --- | --- | --- |
| Host ngắt kết nối khi trận đang chạy | Xử lý sự cố phiên, không công bố đội thắng sai | Thông báo kết nối và trạng thái lưu kết quả |
| --- | --- | --- |

Nếu đồng hồ hết đúng lúc người mang mẫu còn trong vùng, trận vào hiệp phụ. Bản thiết kế giới hạn hiệp phụ tối đa **60 giây**; mã hiện tại chưa có giới hạn này, nên phải triển khai và kiểm thử trước khi trình bày như luật đã hoạt động.

**Thứ tự xét điều kiện** cần thống nhất ở host: (1) nếu tiến độ chuyển mẫu đã đầy thì Ngăn Dịch thắng; (2) nếu không còn Survivor hoạt động thì Dịch Bệnh thắng; (3) nếu hết giờ thì xét có đủ điều kiện vào hiệp phụ không; (4) trong hiệp phụ, xét lại tiến độ, người mang mẫu và thời hạn. Thứ tự này tránh việc hai máy hiển thị hai đội thắng khác nhau ở cùng một khung thời gian. Một trận chỉ ghi một kết quả và một lý do kết thúc.

## Teams and roles

Thiết kế đề nghị cho bản báo cáo: **1 DCA, 1 Infected, còn lại là Survivor** trong phòng 4–6 người. DCA thuộc đội Ngăn Dịch. Người chơi bị chuyển hóa đổi sang đội Dịch Bệnh. Bộ chia vai hiện tại có thể gán 2 Infected cho phòng 4–6 người; nhóm phải sửa cấu hình hoặc sửa GDD sau playtest, không dùng đồng thời hai con số.

| **Quy mô phòng** | **Survivor đề nghị** | **DCA** | **Infected đầu trận** | **Câu hỏi cân bằng cần thử** |
| --- | --- | --- | --- | --- |
| 4 người | 2   | 1   | 1   | Hai Survivor có đủ thời gian chia nhiệm vụ và cứu nhau không? |
| --- | --- | --- | --- | --- |

| **Quy mô phòng** | **Survivor đề nghị** | **DCA** | **Infected đầu trận** | **Câu hỏi cân bằng cần thử** |
| --- | --- | --- | --- | --- |
| 5 người | 3   | 1   | 1   | Infected có tạo đủ áp lực khi ba người làm task song song không? |
| --- | --- | --- | --- | --- |
| 6 người | 4   | 1   | 1   | Nhiệm vụ có quá dễ hoặc quá nhanh không? |
| --- | --- | --- | --- | --- |

Bảng trên là **phương án thiết kế cần chốt**, không phải kết quả trả về của RoleAssigner hiện tại. Nếu test chứng minh phòng lớn cần hai Infected, nhóm phải công bố một bảng mới và sửa điều kiện nhiệm vụ, thời lượng, UI lobby tương ứng.

## Pre-match and hints

Người chơi tạo/vào phòng bằng mã, chọn vai ưu tiên nếu có, bấm sẵn sàng và xem mục tiêu vai. Hướng dẫn đầu mỗi giai đoạn chỉ có một câu ngắn và không che thao tác. Quiz trước trận là **mục tiêu phát triển**, chưa là điều kiện bắt đầu trận cho đến khi luồng được kiểm thử.

**Dòng màn hình trước trận:** màn đăng nhập → lobby/phòng mã → danh sách người chơi và trạng thái sẵn sàng → màn giới thiệu vai → bắt đầu đồng hồ. Nút bắt đầu của host chỉ hoạt động khi điều kiện phòng đạt; client phải thấy ai chưa sẵn sàng hoặc ít nhất có trạng thái “đang chờ”. Nếu không đủ người hoặc tải scene thất bại, nhóm cần thông báo và cho phép thử lại mà không tạo hai phiên mạng song song.

**Gợi ý trong trận:** khi một giai đoạn mới mở, HUD hiện tên giai đoạn, một mục tiêu ngắn cho vai của mình và dấu chỉ tới khu nhiệm vụ. Ví dụ Survivor thấy “Tìm nhiên liệu và khôi phục máy phát”; DCA thấy “Theo dõi đường đến khu điện”; Infected thấy “Cản đội sửa điện”. Gợi ý chỉ kéo dài vài giây, sau đó nằm trong bảng nhiệm vụ để người chơi xem lại.

# Game sections

## Match flow

| **Giai đoạn** | **Mục tiêu Ngăn Dịch** | **Áp lực của Infected** | **Điều kiện qua giai đoạn** |
| --- | --- | --- | --- |
| 1\. Khôi phục điện | Tìm nhiên liệu, xử lý bảng máy phát và tủ điện | Phục kích người đi lấy vật phẩm | Đủ số nhiệm vụ điện đã cấu hình |
| --- | --- | --- | --- |
| 2\. Mở Kho Mật | Hoàn thành nhiệm vụ khu nghiên cứu, giải toán trên bàn phím số để mở cửa | Chặn hành lang, gây bệnh và áp sát quấy rối | Cửa mở và lấy được phần công thức cần thiết |
| --- | --- | --- | --- |
| 3\. Điều chế mẫu | Đọc phiếu, chọn đúng thứ tự **3 mẫu A/B/C** tại trạm | Quấy rối trạm và người cầm phiếu | Tạo được Mẫu Vaccine Gốc |
| --- | --- | --- | --- |
| 4\. Sơ tán | Mang mẫu vào vùng chuyển giao và giữ tiến độ | Đẩy người mang mẫu ra khỏi vùng | Tiến độ đạt 100% |
| --- | --- | --- | --- |

**Giai đoạn 1 - Khôi phục điện.** Survivor chia nhau tìm nhiên liệu và xử lý các điểm điện đang mở. Một người thao tác với máy phát, người còn lại có thể xử lý tủ điện hoặc bảo vệ lối tiếp cận. DCA dùng thông tin bản đồ và các camera còn hoạt động nếu scene cho phép; không được nói tất cả camera đều tắt nếu build hiện tại chưa cấu hình như vậy. Infected tận dụng lúc Survivor dừng ở giao diện nhiệm vụ, nhưng phải chọn mục tiêu vì di chuyển giữa các phòng mất thời gian. Khi đủ task, host công bố giai đoạn mới cho mọi máy.

**Giai đoạn 2 - Mở Kho Mật.** Đội đi sâu vào khu nghiên cứu. Cửa mật mã tạo một nút phối hợp: người thao tác giải toán trên bàn phím số cần được đồng đội bảo vệ trước sự áp sát của Infected. Một lần nhập sai đáp án phải có phản hồi cụ thể và số lần sai bị phạt khóa tạm thời (lockout ngắn), không khóa vĩnh viễn. Giai đoạn hoàn tất khi cửa mở và người chơi lấy được mảnh công thức vắc-xin bên trong.

**Giai đoạn 3 - Điều chế mẫu.** Các manh mối về ba mẫu A/B/C được ghép lại ở trạm pha chế. Người thao tác xem thứ tự, chọn mẫu và xác nhận. Nếu sai, trạm báo lượt thử còn lại và thời gian chờ nếu có. Infected nên có cách gây gián đoạn hữu hạn, không xóa vĩnh viễn tiến độ và tạo trận không thể thắng. Hiện quyền phá trạm trong code đang thuộc DCA; đó là lỗi cần sửa trước khi dùng mô tả Infected phá trạm trong demo.

**Sơ tán - Chuyển giao mẫu.** Khi mẫu xuất hiện, nhiệm vụ đổi từ đứng tại trạm sang di chuyển và giữ vùng. HUD đánh dấu vị trí vùng hợp lệ, người mang mẫu và tiến độ. Đồng đội có việc hộ tống; DCA mở hoặc khóa cửa phù hợp; Infected cố kéo người mang mẫu rời vùng. Nếu mẫu bị rơi, trạng thái phải cập nhật trên mọi máy và đội Ngăn Dịch phải có cách nhặt lại. Bản đầu chỉ dùng **một vùng sơ tán** khớp code hiện có; hai bãi chọn lựa là phương án sau khi bản một vùng chạy ổn định.

Bộ điều phối trận trong mã hỗ trợ giai đoạn với nhóm task và số task bắt buộc. **Danh sách task và thứ tự trên đây là cấu hình mục tiêu.** Hiện chưa tìm thấy component MatchFlowManager trong các scene Unity đã kiểm tra; nhóm phải gắn nó, điền task pool và chạy một trận đầy đủ để xác nhận.

| **Thành phần cấu hình** | **Ý nghĩa** | **Cách đặt cho bản đầu** |
| --- | --- | --- |
| taskPool | Các nhiệm vụ có thể được chọn ở giai đoạn | Chỉ gồm task đã có prefab hợp lệ trên map chính |
| --- | --- | --- |
| activeCount | Số nhiệm vụ bật trong một trận | Đặt nhỏ để người chơi gặp ít nhất một biến thể nhưng không quá tải |
| --- | --- | --- |
| requiredCount | Số task phải xong để qua giai đoạn | Không vượt số task đang bật; task bắt buộc phải được tính |
| --- | --- | --- |
| infectedEvolutionBonus | Điểm cho Infected khi đội kia qua giai đoạn | Chỉnh sau khi đo tốc độ tiến hóa thực tế |
| --- | --- | --- |
| extractionZone | Vùng kiểm tra người mang mẫu | Bắt buộc gán, tránh thắng ngay khi xong pha cuối |
| --- | --- | --- |

**Ví dụ một trận mục tiêu:** phút 0 nhận vai; phút 1–4 sửa điện; phút 4–8 mở Kho Mật; phút 8–12 pha mẫu; phút 12–15 chuyển giao. Đây là mốc để quan sát trong playtest, không phải đồng hồ ép chuyển giai đoạn. Nếu đa số trận vẫn ở pha điện khi gần hết giờ, giảm khối lượng task hoặc tăng độ rõ của chỉ dẫn trước khi chỉnh sức mạnh Infected.

## Tasks and validation

| **Nhiệm vụ** | **Tương tác chính** | **Quy tắc hoàn thành** | **Tình trạng** |
| --- | --- | --- | --- |
| Máy phát | Nối tuyến, chỉnh điện áp, chỉnh tần số | Xong cả ba bước của bảng điều khiển | Có mã GeneratorPuzzleManager; cần kiểm tra liên kết với task mạng |
| --- | --- | --- | --- |
| Tủ điện | Kéo dây vào đầu đúng màu | Nối đủ các dây yêu cầu | Có mã mini game; cách báo hoàn thành lên host cần kiểm thử |
| --- | --- | --- | --- |
| Mở Cửa Kho Mật | Người ở cửa giải phép tính trên bàn phím | Giải đúng đủ các lượt phép tính toán học | Có mã bàn phím số giải phép tính |
| --- | --- | --- | --- |
| Trạm pha chế | Đọc ba phiếu, chọn thứ tự A/B/C | Host xác nhận thứ tự đúng và sinh mẫu | Có mã ba mẫu và giới hạn thử |
| --- | --- | --- | --- |
| Vùng sơ tán | Người cầm mẫu ở trong vùng | Thanh tiến độ đầy | Có mã ExtractionZone; cần tích hợp scene |
| --- | --- | --- | --- |

### Máy phát và tủ điện

Ở bảng máy phát, người chơi lần lượt nối tuyến điện, chỉnh điện áp và chỉnh tần số theo tín hiệu giao diện. UI cần cho biết bước hiện tại, mục tiêu và thao tác kế tiếp. Khi rời bảng giữa chừng, trạng thái lưu hay reset phải nhất quán giữa host/client; bản demo nên chọn một quy tắc đơn giản và hiện rõ. Mini game nối dây có các đầu màu để ghép; mỗi cặp đúng khóa lại, cặp sai trở về vị trí ban đầu. Nếu có cảnh báo hoặc hiệu ứng chập điện, phải ghi rõ hình phạt và thời gian chờ trong bản cân bằng sau khi test.

| **Trường hợp** | **Phản hồi cần có** | **Kiểm tra** |
| --- | --- | --- |
| Thiếu nhiên liệu | Báo số lượng còn thiếu ở bảng máy phát | Không mở giao diện chỉnh điện quá sớm |
| --- | --- | --- |
| Một dây được nối đúng | Đầu dây khóa và mọi client thấy cùng trạng thái | Không tính hai lần khi client bấm lặp |
| --- | --- | --- |
| Người thao tác rời UI | Trả con trỏ và điều khiển nhân vật bình thường | Không mắc kẹt ở camera mini game |
| --- | --- | --- |
| Xong đủ task của giai đoạn | Banner giai đoạn kế tiếp và task cũ dừng tương tác | Host/client cùng đổi pha |
| --- | --- | --- |

### Cửa Kho Mật

Cơ chế mở Cửa Kho Mật được thực hiện thông qua bàn phím số trực tiếp trên cửa (hoặc giao diện bàn phím). Người chơi (Survivor) cần giải các phép tính toán học ngẫu nhiên (cộng, trừ, nhân, chia) hiển thị trên màn hình bàn phím để nhập đáp số chính xác:
- Mỗi lần mở yêu cầu hoàn thành các lượt tính toán (ví dụ: 3 lượt liên tiếp).
- Số lần nhập sai là hữu hạn trước khi bị khóa tạm thời (phạt thời gian chờ/lockout ngắn), **hoàn toàn không khóa vĩnh viễn** để tránh kẹt tiến trình trận đấu. Hết thời gian phạt, bàn phím mở lại cho phép người chơi tiếp tục thử lại với câu hỏi mới.
- Nếu sau một khoảng thời gian người chơi chưa mở được cửa, hệ thống có thể cung cấp gợi ý hoặc hỗ trợ có kiểm soát; thời điểm và thông số cân bằng được chốt sau playtest.

Quy trình kiểm tra: Bàn phím tạo câu hỏi phép tính → Survivor tính toán và nhập đáp án → Hệ thống xác thực → Đúng đủ các lượt thì cửa mở khóa. Nếu người nhập rời vị trí hoặc bị tấn công giữa chừng, trạng thái được bảo toàn hoặc làm mới an toàn để người khác có thể tiếp tục.

### Trạm pha chế

Người chơi thu thập/đọc ba phiếu, suy ra thứ tự của **ba mẫu A/B/C**, rồi chọn trên trạm. UI phải cho phép xem lại manh mối và xóa lựa chọn trước khi xác nhận. Host kiểm tra chuỗi cuối; client không tự sinh Mẫu Vaccine Gốc. Code hiện có bộ đếm lượt thử và thời gian chờ. Thiết kế yêu cầu sau khi hết lượt, trạm mở lại sau thời gian ngắn để không có trạng thái thua ngầm; số giây chính xác phải lấy từ build đã khóa.

| **Trường hợp** | **Kết quả mong muốn** |
| --- | --- |
| Chưa có phiếu cần thiết | Trạm nói rõ đang thiếu gì; không cho hoàn tất bằng đoán mò nếu đó là luật nhóm chốt |
| --- | --- |
| Chọn đúng thứ tự | Một mẫu hợp lệ xuất hiện; task hoàn thành đúng một lần |
| --- | --- |
| Chọn sai | Mất một lượt, có phản hồi và có thể thử lại sau luật chờ |
| --- | --- |
| Trạm bị phá | Có thời gian sửa hoặc tự phục hồi; người chơi luôn có đường quay lại nhiệm vụ |
| --- | --- |
| Người tạo mẫu rời trận | Mẫu vẫn tồn tại theo trạng thái host và có người khác nhận |
| --- | --- |

### Vùng sơ tán

Code hiện có một ExtractionZone: chỉ Survivor đang hoạt động, ở trong vùng và giữ đúng item mới tăng tiến độ. Mỗi giây có người hợp lệ, tiến độ tăng theo thời gian; khi không có, tiến độ giảm theo cấu hình. Với thời gian giữ 20 giây, ví dụ một người đứng liên tục 12 giây, rời vùng 4 giây rồi quay lại, thanh **không** nên trở về 0 nếu luật giảm tiến độ đang bật. HUD phải hiện đủ rõ để cả hai đội biết việc đẩy người mang mẫu ra khỏi vùng có tác dụng.

Không ghi buff đồng đội đứng cùng, mức bệnh làm chậm thanh hoặc quyền DCA chọn bãi như tính năng hiện tại: hàm TickExtraction() chưa tính các biến đó. Nếu nhóm muốn thêm, mỗi quy tắc cần trường cấu hình, trường đồng bộ mạng và bài thử độc lập.

Các cơ chế bổ sung ngoài bảng trên chỉ được đưa vào vòng chơi chính sau khi có bằng chứng tích hợp trong scene và một trận kiểm thử đầy đủ.

## Multiplayer and disconnection

Host là nguồn trạng thái trận. Người chơi dùng phòng có mã và voice chat để phối hợp. Khi client rời trận hoặc host ngắt kết nối, giao diện cần báo nguyên nhân và đưa người chơi về lobby an toàn. Chính sách giữ chỗ 30 giây, bot thay người và phạt rời trận chưa được xác nhận trong mã, nên chưa là luật sản phẩm.

| **Sự kiện mạng** | **Người chơi cần thấy** | **Host hoặc client cần làm** |
| --- | --- | --- |
| Không tạo được phòng | Lý do ngắn, nút thử lại | Dọn runner lỗi trước khi tạo phiên khác |
| --- | --- | --- |
| Người chơi rời lobby | Danh sách và trạng thái sẵn sàng cập nhật | Tính lại điều kiện bắt đầu |
| --- | --- | --- |
| Client rời trận | Thông báo đội mất một người | Áp dụng luật nhân vật rời trận đã chốt; không tạo vai trùng |
| --- | --- | --- |
| Host rời trận | Thông báo phiên kết thúc hoặc chuyển host nếu đã hỗ trợ | Không gửi báo cáo thắng/thua giả |
| --- | --- | --- |
| Voice chat chưa kết nối | Biểu tượng micro hoặc kênh lỗi | Người chơi vẫn có phương tiện xem mục tiêu chính |
| --- | --- | --- |

**Nguyên tắc phân quyền:** host quyết định pha, task đã xong, item nhiệm vụ, điểm tiến hóa và kết quả trận. Client gửi thao tác và hiển thị kết quả được xác nhận. Mini game cục bộ có thể tự vẽ UI để phản hồi nhanh, nhưng không tự tuyên bố thắng trận. Cần thử hai máy với độ trễ mạng khác nhau để xem thông báo pha và tiến độ có trùng nhau không.

# Rewards

OUTBREAK không dùng tiền tệ, cửa hàng hay nâng cấp vĩnh viễn trong phạm vi bản báo cáo. Phản hồi chính sau trận gồm đội thắng, lý do thắng/thua, thời lượng và tiến độ nhiệm vụ. Infected nhận điểm tiến hóa **trong trận**; điểm này đặt lại ở trận sau. Quiz là phần học tập tách khỏi điều kiện thắng. Không công bố điểm ý thức cộng đồng hoặc mức tiến bộ học tập trước khi có phép đo và dữ liệu thật.

## Progress feedback inside a match

| **Thời điểm** | **Phản hồi cho Ngăn Dịch** | **Phản hồi cho Dịch Bệnh** |
| --- | --- | --- |
| Xong một task | Task đổi trạng thái, tổng tiến độ giai đoạn cập nhật | Tín hiệu âm thanh hoặc vị trí nếu task đó có thiết kế gây tiếng ồn |
| --- | --- | --- |
| Qua giai đoạn | Banner mục tiêu mới, khu nhiệm vụ tiếp theo mở | Điểm tiến hóa thưởng theo cấu hình, biết khu vực tiếp theo có thể bị tấn công |
| --- | --- | --- |
| Mẫu được tạo | HUD chỉ đường tới vùng sơ tán và người đang giữ mẫu | Thông báo pha cuối bắt đầu; tập trung ngăn chuyển giao |
| --- | --- | --- |
| Kết thúc | Đội thắng và lý do cụ thể | Cùng một kết quả và thời điểm trên mọi client |
| --- | --- | --- |

**Điểm tiến hóa Infected:** bảng mã có ngưỡng 60, 150 và 260; hành động cắn có hằng số điểm cơ sở. MatchFlowManager có trường thưởng khi qua giai đoạn, nhưng giá trị từng pha phụ thuộc Inspector. Không đưa bảng thưởng +5/+20/+30 của PDF cũ thành thông số chính thức khi chưa đối chiếu code và scene. Bảng cân bằng cuối phải liệt kê từng nguồn điểm, giới hạn cày điểm và ví dụ một trận thực tế.

## Result screen

Màn tổng kết cần trả lời ba câu hỏi trong vài giây: **ai thắng**, **vì sao**, và **điều gì đã xảy ra**. Bản tối thiểu hiển thị tên đội thắng, lý do kết thúc (VaccineDelivered, AllSurvivorsDown, TimeUp), thời lượng, số Survivor bị chuyển hóa và nút về lobby. Nếu có log task đáng tin cậy, có thể bổ sung thời gian từng giai đoạn và đóng góp theo vai. Không đưa một câu nhận xét học tập hoặc điểm cộng đồng tự sinh vào màn này trước khi có dữ liệu và quy tắc tính minh bạch.

| **Chỉ số định đưa lên màn cuối** | **Nguồn dữ liệu phải có** | **Cách tránh hiểu sai** |
| --- | --- | --- |
| Thời lượng trận | Đồng hồ host | Ghi rõ có tính briefing/hiệp phụ hay không |
| --- | --- | --- |
| Người bị chuyển hóa | Sự kiện đổi vai xác nhận bởi host | Đếm từng người một lần |
| --- | --- | --- |
| Nhiệm vụ đã hoàn tất | Sự kiện GameTaskObject được host chấp nhận | Không tính thao tác cục bộ chưa xác nhận |
| --- | --- | --- |
| Kết quả quiz | API học tập, gắn ID phiên | Không trộn dữ liệu seed với người chơi thật |
| --- | --- | --- |

# Roles, abilities and items

## Survivor

Survivor di chuyển, thu thập, giải nhiệm vụ và cứu đồng đội. Khi bị hạ gục, đồng đội có khoảng thời gian cứu trước khi chuyển hóa theo thông số build. Cần hiển thị rõ sức khỏe, trạng thái bệnh, thời gian gục và tác dụng của vật phẩm cứu.

**Vòng quyết định của Survivor:** xem nhiệm vụ đang mở → chọn đi một mình hay đi cùng người khác → thu thập hoặc thao tác → phản ứng với cảnh báo từ DCA → cứu người nếu lợi ích lớn hơn rủi ro → chuyển sang giai đoạn mới.

Người chơi không nên phải nhớ toàn bộ đường đi: chỉ dẫn mục tiêu theo giai đoạn và nhãn khu vực hỗ trợ định hướng.

| **Trạng thái** | **Survivor còn làm được gì** | **Đồng đội cần biết gì** |
| --- | --- | --- |
| Bình thường | Di chuyển, dùng vật phẩm, làm task | Vị trí và nhiệm vụ đang làm |
| --- | --- | --- |
| Bị ảnh hưởng bởi bệnh | Vẫn hoạt động nhưng có thể gặp bất lợi theo PlayerState | Có cần vật phẩm hỗ trợ hay đổi người làm task không |
| --- | --- | --- |
| Gục | Chờ cứu hoặc chuyển hóa theo timer | Vị trí, thời gian còn lại, đường tiếp cận |
| --- | --- | --- |
| Được cứu | Trở lại hành động theo trạng thái hồi phục | Có thể tiếp tục nhiệm vụ hay nên rút lui |
| --- | --- | --- |

**Cứu đồng đội** phải là một quyết định có rủi ro: người cứu dừng tại chỗ và có thể bị Infected quay lại tấn công. UI hiện tiến độ cứu; hủy khi người cứu rời tầm hoặc bị gián đoạn. Thời gian cứu bằng tay hay vật phẩm lấy từ prefab build, không dùng con số giả định trong tài liệu cuối.

## DCA

DCA dùng bản đồ, camera, cửa và bảng điều khiển để hỗ trợ Survivor. DCA thắng cùng đội Ngăn Dịch. Quyền điều khiển camera, cửa và nhiệm vụ sửa camera đã có các thành phần trong mã; khả năng robot cách ly và chọn bãi đáp cần xác nhận bằng scene và playtest. Mọi quyết định của DCA cần có phản hồi cho cả đội, đặc biệt khi khóa cửa làm đồng đội đổi đường.

| **Công cụ** | **Thông tin/hành động** | **Giá trị phối hợp** | **Điều phải kiểm thử** |
| --- | --- | --- | --- |
| Camera | Quan sát góc nhìn cố định | Cảnh báo Infected đang đến, xác nhận hành lang an toàn | Camera đang hỏng hoặc bị phủ bẩn có bị vô hiệu đúng không |
| --- | --- | --- | --- |
| Tablet/bản đồ | Xem vị trí các hệ thống được phép hiện | Dẫn Survivor tới task hoặc lối vòng | Marker có đồng bộ và không lộ thông tin cấm cho hai đội |
| --- | --- | --- | --- |

| **Công cụ** | **Thông tin/hành động** | **Giá trị phối hợp** | **Điều phải kiểm thử** |
| --- | --- | --- | --- |
| Cửa điều khiển | Đóng/mở lối đi theo quyền DCA | Tạo thời gian cho đồng đội hoặc rút lui | Cửa không nhốt vĩnh viễn người chơi; quyền host xác nhận |
| --- | --- | --- | --- |
| Voice | Truyền tin ngắn, rõ | Thay cho việc gửi toàn bộ thông tin lên HUD của Survivor | Mất voice vẫn cho biết mục tiêu chính của trận |
| --- | --- | --- | --- |

Ví dụ chỉ dẫn DCA hiệu quả: “Infected đi qua camera hành lang Đông; hai bạn ở bảng điện đổi sang cửa Tây; tôi mở cửa trong ba giây.” Thiết kế camera và door UI nên hỗ trợ câu lệnh cụ thể như vậy, thay vì chỉ có nhiều nút mà DCA không biết nên ưu tiên gì.

## Infected

Infected theo dấu, tấn công, gây trạng thái bệnh và tiến hóa. Mốc điểm 60/150/260 có trong bảng tiến hóa; cấp cao còn bị ràng buộc bởi thời gian trận trong mã hiện tại. Kỹ năng được chọn qua hệ loadout, nên không mô tả như người chơi sở hữu đồng thời mọi kỹ năng. Nhánh phá trạm pha chế phải kiểm tra quyền tương tác: mã hiện tại cho DCA thao tác phá trạm, trái với vai trò đồng đội.

| **Cấp trong code** | **Mốc điểm** | **Giới hạn thời gian hiện có** | **Quyết định chơi** |
| --- | --- | --- | --- |
| Mới Thức Tỉnh | 0   | Đầu trận | Theo dấu và chọn người đi lẻ |
| --- | --- | --- | --- |
| Thích Nghi | 60  | Không có mốc phút bổ sung | Chọn hướng kỹ năng phù hợp đội đối diện |
| --- | --- | --- | --- |
| Biến Dị | 150 | Từ phút 7 | Gây áp lực ở nhiệm vụ trọng yếu |
| --- | --- | --- | --- |
| Chủng Trội | 260 | Từ phút 13 | Dồn sức ngăn người mang mẫu ở cuối trận |
| --- | --- | --- | --- |

Đủ điểm không tự lên cấp; hệ tiến hóa yêu cầu người chơi giữ thao tác trong **4 giây**. HUD cần nêu rõ cả điểm còn thiếu và điều kiện thời gian, vì người chơi có thể đủ 150 điểm nhưng chưa đến phút 7. Nếu nhóm chuyển điều kiện mở cấp sang mốc giai đoạn như GDD cũ đề xuất, phải sửa code và kiểm thử nhịp trận trước khi thay bảng này.

**Bộ kỹ năng hiện có trong mã** gồm các biến thể Sốt, vệt lây nhiễm, Tê Liệt và Bùng Phát, với hồi chiêu và cửa sổ kích hoạt riêng. Bản nộp cần chụp HUD lựa chọn kỹ năng, ghi mỗi kỹ năng mở ở cấp nào và giới hạn mang theo. Chi tiết phần trăm sát thương, tốc độ và hồi chiêu nên lấy từ prefab/script của build cuối; không dùng bảng số của bản 6.1 vì nhiều dòng không trùng mã hiện tại.

## Items (Vật phẩm)

Mục tiêu thiết kế: vật phẩm tạo ra lựa chọn chiến thuật, hỗ trợ hoàn thành nhiệm vụ và duy trì nhịp trận. Vật phẩm được chia thành năm phân hệ để người chơi nhận biết nhanh công dụng, còn nhóm phát triển có thể quản lý dữ liệu và hành vi nhất quán.

### 6.4.1 Nguyên tắc vận hành và đồng bộ mạng

Host-authoritative (Photon Fusion 2). Các thao tác nhặt (Pickup), thả (Drop), sử dụng (Execute) và chuyển giao phải được gửi tới Host/StateAuthority để xác thực. Host kiểm tra khoảng cách tương tác tối đa 2,5 m, trạng thái nhân vật, quyền sử dụng và sức chứa kho đồ trước khi cập nhật trạng thái mạng. Client chỉ hiển thị kết quả đã được xác nhận.

Vật phẩm đặt trên bản đồ phải đồng bộ trạng thái nhặt. Khi Host xác nhận nhặt thành công, trạng thái vật phẩm và hiển thị Mesh Renderer/Collider phải được cập nhật nhất quán trên các Client để tránh hai người cùng nhặt một vật phẩm.

Kiến trúc hành vi. Mỗi loại vật phẩm nên có hành vi riêng thông qua IItemBehavior; ItemBehaviorDispatcher ánh xạ ItemId tới hành vi tương ứng. Cách tổ chức này tách logic vật phẩm khỏi InventoryManager và giúp bổ sung vật phẩm mà không làm phình bộ quản lý kho đồ.

### 6.4.2 Phân hệ 1 — Vật phẩm mục tiêu và nhiệm vụ (Objective / Quest Items)

Vật phẩm trong nhóm này mở khóa nhiệm vụ hoặc trực tiếp quyết định điều kiện chiến thắng. Riêng item_vaccine_ultra là Objective Item, không được có thao tác tiêu thụ thông thường.

| **STT** | **Tên hiển thị** | **ItemId** | **Hành vi / mục đích** | **Vị trí xuất hiện** |
| --- | --- | --- | --- | --- |
| 1.1 | Vắc-xin Đặc Hiệu Siêu Cấp | item_vaccine_ultra | Mẫu mục tiêu duy nhất: chuyển giao tại ExtractionZone trong 20 giây hoặc dùng để thanh lọc Infected ở cự ly ≤ 1,8 m theo luật CureInfected. Không có nút tiêu thụ. | Một lọ sau khi pha đúng công thức tại Trạm pha chế Lab 3 |
| --- | --- | --- | --- | --- |
| 1.2 | Tài liệu Nghiên cứu Y tế | item_document | Tài liệu hồ sơ phục vụ máy phân tích tài liệu và nhiệm vụ y tế; có thể nhặt và kích hoạt sự kiện phân tích. | Phòng Lưu trữ Hồ sơ, tầng 1 |
| --- | --- | --- | --- | --- |
| 1.3 | Mảnh Công thức Vắc-xin 1 | item_mg4_formula_frag_1 | Cung cấp thông tin nồng độ Dung môi A. | Bàn làm việc Khu Y tế |
| --- | --- | --- | --- | --- |
| 1.4 | Mảnh Công thức Vắc-xin 2 | item_mg4_formula_frag_2 | Cung cấp thứ tự pha trộn Tiền chất B. | Bàn phân tích mẫu Khu Cách ly |
| --- | --- | --- | --- | --- |
| 1.5 | Mảnh Công thức Vắc-xin 3 | item_mg4_formula_frag_3 | Cung cấp tỷ lệ mẫu Enzym C. | Bên trong Cửa Kho Mật, sau khi mở |
| --- | --- | --- | --- | --- |
| 1.6 | Ống Nghiệm Rỗng MG4 | item_mg4_empty_phial | Ô tương tác chứa mẫu tại Trạm pha chế. | Kệ Lab 3 |
| --- | --- | --- | --- | --- |
| 1.7 | Lọ Hóa Chất Tiền Chất | item_mg4_prepared_vial | Kích hoạt chu trình điều nhiệt PicPod2. | Tủ bảo ôn hóa chất |
| --- | --- | --- | --- | --- |

### 6.4.3 Phân hệ 2 — Trang bị chiến thuật (Tactical Gear)

| **STT** | **Tên hiển thị** | **ItemId** | **Tác động gameplay** | **Quy tắc / vị trí** |
| --- | --- | --- | --- | --- |
| 2.1 | Đèn Pin Khám Phá | item_flashlight | Chiếu sáng góc 60°, tầm 18 m; năng lượng không giới hạn theo thiết kế. | Trang bị mặc định cho Survivor khi vào trận |
| --- | --- | --- | --- | --- |
| 2.2 | Máy Tính Bảng DCA | item_dca_tablet | Truy cập CCTV, điều khiển cửa và xem bản đồ mini. | Chỉ DCA Operator |
| --- | --- | --- | --- | --- |
| 2.3 | Radar Quét Sinh Học | item_radar | Đánh dấu Survivor và Infected trong bán kính 20 m trong 5 giây; hồi chiêu 30 giây. | Hiếm; tỷ lệ dự kiến 8–15% tại bàn điều hành |
| --- | --- | --- | --- | --- |
| 2.4 | Thẻ Từ An Ninh | item_keycard / Key | Mở cửa phụ hoặc tủ thuốc khi mất điện. | Rải tại phòng làm việc |
| --- | --- | --- | --- | --- |

### 6.4.4 Phân hệ 3 — Dược phẩm và vật tư y tế tiêu hao (Medical Consumables)

Vật phẩm tiêu hao chỉ bị trừ khỏi Hotbar khi hành động sử dụng hoàn tất thành công. Thời gian dưới đây là thông số thiết kế cần xác nhận với prefab và bản build cuối.

| **STT** | **Tên hiển thị** | **ItemId** | **Thời gian dùng** | **Hiệu quả thiết kế** | **Tỷ lệ xuất hiện** |
| --- | --- | --- | --- | --- | --- |
| 3.1 | Ống Tiêm Hạ Sốt | item_vaccine_fever | 2,0 s | Cứu người đang gục tức thì hoặc hồi 30 HP và xóa sốt lâm sàng. | Cực hiếm: 2–5% |
| --- | --- | --- | --- | --- | --- |
| 3.2 | Hộp Sơ Cứu Chuẩn | item_medkit | 3,5 s | +40 HP và +20 Stamina. | Hiếm: 8–15% |
| --- | --- | --- | --- | --- | --- |
| 3.3 | Băng Cứu Thương | resource_bandage | 1,5 s | +30 HP và +40 Stamina; có thể là nguyên liệu chế tạo Medkit. | Phổ thông: 60–70% |
| --- | --- | --- | --- | --- | --- |
| 3.4 | Ống Tiêm Adrenaline | item_adrenaline | 1,0 s | Hồi đầy Stamina và tăng 35% tốc độ chạy trong 10 giây. | Cực hiếm: 2–5% |
| --- | --- | --- | --- | --- | --- |
| 3.5 | Vỉ Thuốc Paracetamol | item_paracetamol | 1,5 s | Hạ sốt 2 bậc; giảm 50% tốc độ tụt Stamina do bệnh. | Trung bình: 25–35% |
| --- | --- | --- | --- | --- | --- |
| 3.6 | Thuốc An Thần | item_sedative | 1,5 s | Giảm 60 cuồng nộ/hoảng loạn; tăng 40% vùng an toàn QTE. | Hiếm: 8–15% |
| --- | --- | --- | --- | --- | --- |
| 3.7 | Viên Tăng Miễn Dịch | item_vitamin_c | 1,0 s | Giảm 50% tích tụ độc tố môi trường trong 180 giây. | Trung bình: 25–35% |
| --- | --- | --- | --- | --- | --- |
| 3.8 | Huyết Thanh Hồi Phục | item_strong_heal | 2,5 s | +70 HP và hồi phục 2 HP/giây trong 15 giây. | Hiếm: 8–15% |
| --- | --- | --- | --- | --- | --- |

### 6.4.5 Phân hệ 4 — Vũ khí tự vệ và trang bị bảo hộ (Defensive / Gear)

Nhóm này chủ yếu khống chế, đẩy lùi hoặc tạo thời gian để Survivor thoát thân; không được mô tả như vũ khí gây sát thương chí mạng nếu thiết kế hiện tại chỉ hỗ trợ hiệu ứng khống chế.

| **STT** | **Tên hiển thị** | **ItemId** | **Cơ chế** | **Tiêu hao / điều kiện** |
| --- | --- | --- | --- | --- |
| 4.1 | Súng Điện Tự Vệ | item_electric_pistol | Raycast 12 m; làm choáng mục tiêu 4,0 giây. | Tiêu hao 1 item_battery mỗi phát |
| --- | --- | --- | --- | --- |
| 4.2 | Gậy Gỗ Tự Vệ | item_walking_stick | Đòn quét 90° trong 2 m; đẩy lùi 3 m và làm choáng 0,5 giây. | Tiêu hao 35 Stamina; hồi chiêu 1,0 giây |
| --- | --- | --- | --- | --- |
| 4.3 | Khẩu Trang Phòng Độc | Mask | Giảm 60% tốc độ tích tụ mầm bệnh khi đi qua vệt Ủ Bệnh. | Hao mòn theo thời gian trong khí độc |
| --- | --- | --- | --- | --- |
| 4.4 | Găng Tay Y Tế Tiệt Trùng | item_gloves | Triệt tiêu phơi nhiễm khi chạm cảm biến bẩn/bề mặt nhiễm khuẩn. | Một lượt cho mỗi thao tác Clean Wall |
| --- | --- | --- | --- | --- |

### 6.4.6 Phân hệ 5 — Vật liệu kỹ thuật, năng lượng và tài nguyên

| **STT** | **Tên hiển thị** | **ItemId** | **Vai trò kỹ thuật** | **Tỷ lệ / vị trí** |
| --- | --- | --- | --- | --- |
| 5.1 | Nhiên Liệu / Than | item_energy | Nạp máy phát phụ trợ ở Hồi 1; cần khoảng 2–3 thùng theo thiết kế. | 5–6 điểm cố định |
| --- | --- | --- | --- | --- |
| 5.2 | Pin Năng Lượng | item_battery | Nguồn đạn cho Súng Điện Tự Vệ. | 25–35% |
| --- | --- | --- | --- | --- |
| 5.3 | Pin Phế Liệu | item_scrap_battery | Linh kiện thay thế hoặc tái chế. | 60–70% |
| --- | --- | --- | --- | --- |
| 5.4 | Cuộn Dây Điện Cũ | item_scrap_wires | Dùng trong mini-game sửa hộp cầu chì/EBox. | 60–70% |
| --- | --- | --- | --- | --- |
| 5.5 | Bộ Tua Vít Sửa Chữa | item_repair_tool | Tăng 50% tốc độ thao tác bảng máy phát theo thiết kế. | Hiếm: 8–15% |
| --- | --- | --- | --- | --- |
| 5.6 | Dung Dịch Sát Khuẩn | resource_antiseptic | Nguyên liệu chế tạo Medkit. | 25–35% |
| --- | --- | --- | --- | --- |
| 5.7 | Vỏ Hộp Dụng Cụ Y Tế | resource_medical_case | Bao bì/nguyên liệu chế tạo Medkit. | 25–35% |
| --- | --- | --- | --- | --- |
| 5.8 | Thấu Kính Camera | item_camera_glass | Sửa CCTV bị Infected phá hoại. | Hiếm: 8–15% |
| --- | --- | --- | --- | --- |
| 5.9 | Đồng Tiền Vàng Cổ | item_gold_coin | Kích hoạt trạm cấp phát tài nguyên khẩn cấp. | Rải ngẫu nhiên |
| --- | --- | --- | --- | --- |
| 5.10 | Lõi Năng Lượng Dự Phòng | Core | Cấp điện cục bộ cho một phòng khi máy phát chưa chạy. | Phòng kho |
| --- | --- | --- | --- | --- |

### 6.4.7 Ma trận phân quyền theo vai trò

| **Nhóm vật phẩm** | **Survivor** | **DCA Operator** | **Infected** |
| --- | --- | --- | --- |
| Objective: item_vaccine_ultra | Nhặt, cất Hotbar, thả, mang sơ tán hoặc tiêm thanh lọc Infected theo điều kiện. Mẫu rơi khi người giữ gục. | Không trực tiếp mang mẫu theo thiết kế hiện tại; hướng dẫn đường/bãi qua voice. | Không nhặt mẫu; có thể tấn công người mang để buộc mẫu rơi. |
| --- | --- | --- | --- |
| Tactical Gear | Dùng đèn pin, radar và các công cụ được cấp. | Dùng tablet để xem camera, điều khiển cửa và đọc thông tin được phân quyền. | Có thể bị radar phát hiện; phá camera chỉ khi hành vi đó được triển khai và kiểm thử. |
| --- | --- | --- | --- |
| Medical Consumables | Dùng vật phẩm hồi phục và hỗ trợ theo điều kiện của từng vật phẩm. | Không sử dụng vật phẩm y tế theo thiết kế hiện tại. | Có thể bị thanh lọc bởi item_vaccine_ultra trong cự ly quy định. |
| --- | --- | --- | --- |
| Defensive / Gear | Dùng súng điện/gậy để khống chế và rút lui. | Điều khiển cửa an ninh từ xa theo quyền được cấp. | Có thể bị choáng hoặc đẩy lùi theo hiệu ứng trang bị. |
| --- | --- | --- | --- |
| Resources | Nhặt nhiên liệu, dây và vật liệu để hoàn thành nhiệm vụ. | Quan sát/chỉ đường tới tài nguyên qua bản đồ và voice. | Gây áp lực hoặc phá hoại mục tiêu chỉ khi luật tương ứng được triển khai. |
| --- | --- | --- | --- |

### 6.4.8 Quy tắc chống kẹt trận (Anti-Softlock)

• Mọi vật phẩm bắt buộc để hoàn thành nhiệm vụ phải có phương án lấy lại hoặc khôi phục nếu bị rơi khỏi map, lỗi spawn hoặc mất do sự cố phiên.

• Khi người giữ item_vaccine_ultra gục, chuyển hóa hoặc rời trận, Host phải làm rơi mẫu tại vị trí hợp lệ; nếu không thể tiếp cận, Host cần đặt lại mẫu tại vị trí đã biết và thông báo trạng thái cho các Client.

• Các mảnh công thức bắt buộc bị mất do lỗi scene phải có cơ chế khôi phục cho bản demo; không được để trạm pha chế rơi vào trạng thái không thể hoàn thành.

• MatchFlowManager, ExtractionZone, ItemDatabase, prefab spawn và UI phải dùng thống nhất ItemId item_vaccine_ultra làm điều kiện mục tiêu chiến thắng; item_vaccine_fever chỉ là vật phẩm tiêu hao y tế.

• UI tuyệt đối không hiển thị nút tiêu thụ cho item_vaccine_ultra. Chỉ cho phép các hành động hợp lệ như nhặt, thả, mang chuyển giao và thanh lọc Infected nếu luật này được bật.

### 6.4.9 Tiêu chí kiểm thử trước khi báo cáo

| **Mã kiểm thử** | **Tình huống** | **Kết quả chấp nhận** |
| --- | --- | --- |
| ITEM-01 | Hai Client nhặt cùng một World Pickup gần như đồng thời. | Chỉ một yêu cầu được Host chấp nhận; mọi máy thấy cùng trạng thái. |
| --- | --- | --- |
| ITEM-02 | Người chơi dùng vật phẩm khi không đủ khoảng cách/không đúng vai/trạng thái không hợp lệ. | Host từ chối yêu cầu; vật phẩm và kho đồ không bị thay đổi sai. |
| --- | --- | --- |
| ITEM-03 | Người cầm item_vaccine_ultra gục hoặc rời trận. | Mẫu rơi hoặc được Host khôi phục ở vị trí đã biết; đội vẫn có thể tiếp tục. |
| --- | --- | --- |
| ITEM-04 | Người chơi cố sử dụng item_vaccine_ultra như thuốc. | Không có nút tiêu thụ; hành động bị từ chối. |
| --- | --- | --- |
| ITEM-05 | Trạm sơ tán kiểm tra item_vaccine_ultra và item_vaccine_fever. | Chỉ đúng ItemId mục tiêu mới làm tăng tiến độ chuyển giao. |
| --- | --- | --- |
| ITEM-06 | Vật phẩm nhiệm vụ bị mất hoặc spawn lỗi. | Có thông báo lỗi và đường khôi phục; trận không bị softlock. |
| --- | --- | --- |

Lưu ý về trạng thái triển khai: các thông số thời gian, hiệu ứng, tỷ lệ xuất hiện và vị trí spawn trong các bảng là thông số thiết kế lấy từ tài liệu bổ sung; cần đối chiếu ItemDatabase, prefab, scene và code của bản build cuối trước khi ghi nhận là tính năng đã hoạt động. Không dùng bảng này thay cho bằng chứng kiểm thử.

# Maps

Phạm vi báo cáo tập trung vào **một bản đồ chính** trong build: cơ sở nghiên cứu sinh học, gồm khu máy phát, tủ điện, phòng DCA, Kho Mật, trạm pha chế và vùng sơ tán. Repo có dữ liệu chọn **hai map**, nhưng Build Settings hiện bật một scene gameplay chính. Nhóm cần quyết định map thứ hai là nội dung demo hay thử nghiệm và cập nhật lobby cho khớp. Bản nộp cần sơ đồ top-down thật từ scene, đánh dấu đường đi, vị trí task, camera, khu xuất hiện và vùng sơ tán.

## Functional zones

| **Khu chức năng** | **Vai trò trong trận** | **Người chơi sẽ quan tâm đến** | **Tình trạng cần xác minh** |
| --- | --- | --- | --- |
| Khu xuất hiện của Ngăn Dịch | Điểm bắt đầu phối hợp | Đường tới nhiệm vụ đầu, vật phẩm gần nhất | Không nằm ngay trong tầm tấn công đầu trận |
| --- | --- | --- | --- |
| Khu máy phát và tủ điện | Trọng tâm giai đoạn 1 | Nhiều điểm làm task để nhóm chia việc | Đủ prefab task và trigger hoạt động |
| --- | --- | --- | --- |
| Phòng điều khiển | Nơi DCA xem công cụ | Tầm quan sát, lối rời phòng, cửa điều khiển | Camera/tablet liên kết đúng scene |
| --- | --- | --- | --- |
| Hành lang và Kho Mật | Nút giao của giai đoạn 2 | Lối tiếp cận, cửa mã, đường vòng | Không chỉ có một đường bị khóa cứng |
| --- | --- | --- | --- |
| Trạm pha chế | Trọng tâm giai đoạn 3 | Tầm nhìn, chỗ phòng vệ, vị trí phiếu | Item tạo thành được đưa đúng cho người chơi |
| --- | --- | --- | --- |
| Vùng sơ tán | Điểm kết thúc | Hướng vào, bán kính vùng, khả năng đẩy người ra | Có ExtractionZone hợp lệ và HUD tiến độ |
| --- | --- | --- | --- |

## Routing and fairness

Map cần có ít nhất hai đường tiếp cận khu nhiệm vụ chính để việc DCA đóng cửa và Infected chặn lối trở thành lựa chọn chiến thuật, không phải khóa chết trận. Hành lang dài cho Infected nhìn rõ mục tiêu nhưng cũng cho Survivor thời gian phát hiện; góc khuất giúp trốn nhưng không nên che hoàn toàn bảng tương tác. Vùng sơ tán cần đủ không gian cho người mang mẫu vào, rời và quay lại để luật thanh tiến độ có ý nghĩa.

**Checklist sơ đồ bản đồ nộp kèm:** hướng Bắc/điểm mốc, vị trí xuất hiện mỗi vai, toàn bộ task bắt buộc, camera, cửa DCA điều khiển, phiếu và vật phẩm, lối vòng, vùng sơ tán. Mỗi ký hiệu có chú giải. Ảnh map phải lấy từ scene đã dùng trong build; không dùng sơ đồ ý tưởng nếu scene khác hẳn.

## Variability

Biến thể mỗi trận nên đến từ lựa chọn task trong taskPool, vị trí vật phẩm hoặc mã cửa, **chỉ khi** hệ thống tương ứng đã được host đồng bộ. Không thay đồng thời cả map, nhiều task và toàn bộ item trong bản demo đầu. Khi thử nghiệm, ghi seed hoặc tổ hợp nhiệm vụ để tái hiện lỗi kẹt trận.

# Tutorial

Hướng dẫn tối thiểu cần dạy: di chuyển, tương tác, xem mục tiêu, chạy/trốn, cứu người và thao tác riêng theo vai. Giới thiệu vai 12 giây có trong thiết kế bộ điều phối. Một phòng tập độc lập và hướng dẫn lần đầu chơi chỉ được ghi là đã hoàn thành sau khi nhóm cung cấp scene và video kiểm chứng.

## First-session flow

| **Thời điểm** | **Nội dung dạy** | **Cách xác nhận người chơi đã hiểu** |
| --- | --- | --- |
| Trước trận | Cách vào phòng, trạng thái sẵn sàng, vai được gán | Người chơi giải thích được đội mình và điều kiện thắng |
| --- | --- | --- |
| 12 giây giới thiệu vai | Một câu mục tiêu, hai thao tác chính, cách xem bảng nhiệm vụ | Người chơi biết việc đầu tiên cần làm |
| --- | --- | --- |
| Gặp task đầu | Nút tương tác và phản hồi đúng/sai | Hoàn thành một tương tác không cần người hướng dẫn chỉ tay |
| --- | --- | --- |
| Có đồng đội gục | Vị trí, thời gian cứu, rủi ro khi cứu | Người chơi biết nên cứu hay gọi đồng đội khác |
| --- | --- | --- |
| Sau trận | Lý do thắng/thua và nút thử lại | Người chơi kể được nguyên nhân kết quả |
| --- | --- | --- |

## Role-specific hints

- **Survivor:** chỉ đường tới nhiệm vụ hiện tại, cách xem manh mối, cách biết đang cầm mẫu và cách cứu người.
- **DCA:** mở tablet/camera, đổi camera, nói vị trí có mốc rõ ràng, đọc trạng thái cửa trước khi đóng.
- **Infected:** theo dấu, quan sát hồi chiêu, điều kiện tiến hóa và cách cản vùng sơ tán.

Gợi ý phải biến mất sau khi người chơi đã hoàn thành thao tác và có thể mở lại từ phần Help. Tránh phủ chữ dài giữa màn hình khi Infected đang đuổi hoặc Survivor đang giải mini game. Cần kiểm thử một người chơi mới không được nhóm giải thích trước để biết gợi ý nào thực sự cần thiết.

# Profile

Hệ đăng nhập Firebase và API hồ sơ đã có mã. Trang hồ sơ báo cáo nên tập trung vào tên, vai chơi và thông tin tài khoản thực tế có lưu. Tỷ lệ thắng, lịch sử mười trận, điểm cộng đồng và đường tiến bộ quiz chỉ xuất hiện khi dữ liệu trận và quiz được lưu bằng API thật; dữ liệu seed không được coi là dữ liệu người chơi.

## Fields and privacy

| **Dữ liệu** | **Mục đích** | **Trạng thái/điều kiện** |
| --- | --- | --- |
| UID tài khoản, tên hiển thị | Nhận diện người chơi trong lobby và API | Có luồng đăng nhập; không đưa UID thô lên màn chiếu |
| --- | --- | --- |
| Tùy chọn cá nhân | Âm lượng, điều khiển, giao diện | Lưu cục bộ hoặc tài khoản theo cách đã triển khai |
| --- | --- | --- |
| Lịch sử trận | Xem vai, kết quả và thời lượng | Chỉ hiển thị khi API ghi trận thật hoạt động |
| --- | --- | --- |
| Kết quả câu hỏi | Xem nội dung học tập còn yếu | Cần phiên quiz, nguồn câu hỏi và sự đồng ý phù hợp |
| --- | --- | --- |

Trang hồ sơ phải có trạng thái rỗng rõ ràng cho người chưa chơi trận nào. Khi API lỗi, màn hình báo không tải được dữ liệu và cho thử lại; không hiện số 0 như thể người chơi đã có thành tích bằng 0. Dữ liệu thử trong SeedController chỉ dành cho phát triển và phải tách khỏi thống kê trình bày với giảng viên.

# Push notifications

Ngoài phạm vi phiên bản báo cáo trên PC.

# Social support

Mời bạn qua mã phòng và phối hợp bằng voice chat. Không thiết kế kết nối mạng xã hội cho phiên bản này.

# In-app purchases

Không có giao dịch trong trò chơi ở phạm vi đồ án.

# HUD and action phase

## Controls

Điều khiển dùng bàn phím và chuột; phím cụ thể lấy từ Input Actions và kiểm tra trên build. Bản nộp cần ảnh HUD của Survivor, DCA và Infected có nhãn cho mục tiêu, thời gian, trạng thái nhân vật và kỹ năng. Tránh ghi một phím cố định nếu scene hoặc input mapping chưa khớp.

| **Nhóm thao tác** | **Phản hồi phải có** | **Rủi ro cần kiểm tra** |
| --- | --- | --- |
| Di chuyển/nhìn/chạy | Nhân vật phản ứng tức thì; thể lực thay đổi rõ | Con trỏ vẫn bị khóa sau khi đóng mini game |
| --- | --- | --- |
| Tương tác vật thể | Prompt cho biết tên và điều kiện dùng | DCA/Infected thao tác nhầm task của Survivor |
| --- | --- | --- |
| Dùng hoặc thả vật phẩm | Ô đồ và vật phẩm trên tay cập nhật | Mẫu nhiệm vụ bị tiêu thụ hoặc rơi ngoài map |
| --- | --- | --- |
| Mở tablet/camera | Chuyển giao diện và quay lại nhân vật | Người chơi còn bị điều khiển camera khi bảng đã đóng |
| --- | --- | --- |
| Dùng kỹ năng Infected | Hiệu ứng, tầm tác động, hồi chiêu | Client thấy trúng nhưng host không tính |
| --- | --- | --- |
| Voice | Biểu tượng đang nói, mức mic phù hợp | Không biết mình đang tắt mic hoặc chưa vào kênh |
| --- | --- | --- |

**Quy tắc thống nhất:** prompt tương tác dùng động từ cụ thể (“Nạp nhiên liệu”, “Nhập mã”, “Cứu đồng đội”), hiện lý do khi không thể làm (“Thiếu phiếu 3”, “Chưa đến giai đoạn 2”), và không để người chơi phải đoán phím từ một đoạn văn dài. Phím phải lấy từ bản build cuối và chụp trong trang Settings để tránh GDD ghi khác game.

## Readability and feedback

Mỗi nhiệm vụ phải cho biết: đang khóa hay đang mở, ai có thể thao tác, tiến độ, lỗi nhập và kết quả. Khi giai đoạn đổi, cả hai đội nhận thông báo ngắn. Khi trận kết thúc, hiển thị kết quả và lý do. Cảnh báo camera bị phá, tủ điện ngắt và mẫu bị rơi phải đủ rõ để người chơi đổi kế hoạch.

| **Khu HUD** | **Survivor** | **DCA** | **Infected** |
| --- | --- | --- | --- |
| Phía trên | Đồng hồ, tên giai đoạn, mục tiêu nhóm | Cùng thông tin trận và trạng thái hệ thống | Đồng hồ, giai đoạn, mục tiêu cản trở |
| --- | --- | --- | --- |
| Góc dưới trái | Sức khỏe, thể lực, trạng thái bệnh | Sức khỏe/thể lực khi rời bảng điều khiển | Thể lực và trạng thái tiến hóa |
| --- | --- | --- | --- |
| Góc dưới phải | Ô vật phẩm, prompt tương tác | Nút camera, bản đồ, cửa khi dùng tablet | Kỹ năng, hồi chiêu, điểm tiến hóa |
| --- | --- | --- | --- |
| Trung tâm khi làm task | Hướng dẫn bước hiện tại, đúng/sai | Thông tin hỗ trợ và vị trí quan sát | Mục tiêu, phản hồi khi trúng hoặc bị chặn |
| --- | --- | --- | --- |

**Ưu tiên thông tin:** đồng hồ và mục tiêu pha phải đọc được từ khoảng cách xem bình thường; cảnh báo bị tấn công ưu tiên hơn thông báo task; chi tiết giải thích nằm trong panel riêng. Dùng màu khác nhau cho đội/vai nhưng vẫn có chữ hoặc icon vì chỉ dùng màu có thể gây nhầm khi trình chiếu chất lượng thấp. Ảnh HUD nộp phải lấy ở độ phân giải chơi thật, có chú thích từng vùng như yêu cầu của mẫu GDD.

## Screen flow and outcomes

Màn chơi đi qua login → lobby → giới thiệu vai → trận → kết quả → lobby. Từ trận mở được Settings/Pause nhưng đồng hồ vẫn chạy. Khi người chơi bị chuyển hóa, UI thay đổi mục tiêu và bộ kỹ năng theo vai mới, tránh giữ bảng nhiệm vụ Survivor. Khi trận kết thúc, khóa các thao tác gây thêm điểm hoặc đổi kết quả, phát màn thắng/thua cho mọi máy, rồi mới đưa về lobby theo bộ đếm chuyển cảnh.

## Incapacitation and pause

Người gục nhìn thấy thời gian còn lại để được cứu. Mở menu tạm dừng không dừng đồng hồ trận nhiều người. Khi người chơi chọn rời trận, cần một thông báo nêu rõ phòng vẫn tiếp tục và nhân vật sẽ được xử lý theo luật rời trận đã chốt; không thể giả định phiên mạng kết thúc cho cả phòng.

# Administration tools

Web quản trị và API hiện hỗ trợ quản lý tài khoản, ngân hàng câu hỏi và nội dung. Bản báo cáo chỉ mô tả màn số liệu trận, tỷ lệ thắng và tiến bộ học tập là **mục tiêu mở rộng** cho đến khi có API lưu báo cáo trận và dữ liệu thật. Câu hỏi AI phải được người quản trị rà soát trước khi dùng trong đánh giá học tập.

| **Màn quản trị** | **Công việc của người quản trị** | **Điều kiện hoàn thành** |
| --- | --- | --- |
| Người dùng | Xem và xử lý tài khoản theo quyền | Có xác thực và phân quyền, thao tác được ghi log |
| --- | --- | --- |
| Ngân hàng câu hỏi | Xem câu hỏi, đáp án, giải thích, nhãn chủ đề; duyệt trước khi phát | Có trạng thái bản nháp/đã duyệt và người duyệt |
| --- | --- | --- |
| Cấu hình vật phẩm | Điều chỉnh vật phẩm được phép sinh nếu API và game đã nối | Thay đổi có phiên bản và không phá phiên trận đang chạy |
| --- | --- | --- |
| Thống kê trận | Xem số trận và phân bố thắng/thua | Dữ liệu từ báo cáo host thật, không phải seed |
| --- | --- | --- |
| Tiến bộ học tập | Xem trước/sau theo phiên và chủ đề | Chỉ hiện khi cặp câu, thời điểm, mẫu người chơi hợp lệ |
| --- | --- | --- |

**Luồng câu hỏi AI đề nghị:** quản trị viên yêu cầu tạo nháp → API nhận câu hỏi → người có chuyên môn kiểm tra nội dung/đáp án/nguồn → câu hỏi được duyệt → game mới lấy vào phiên học tập. Khi AI hoặc mạng lỗi, không thay câu sai bằng một câu khác mà vẫn ghi cùng ID phiên; phải báo rõ nguồn offline và cách tính điểm.

# Development cheats

Các lệnh chuyển giai đoạn, thêm điểm tiến hóa và hiện lời giải chỉ phục vụ kiểm thử nội bộ nếu được triển khai. Không đưa công cụ debug vào bản demo nộp giảng viên.

# Studio Connect

Ngoài phạm vi phiên bản báo cáo.

# Save data

Firebase/Auth và Firestore đã có trong mã cho tài khoản và một số dữ liệu. Tiến độ trận là trạng thái mạng do host điều phối. Lưu kết quả trận, lịch sử cá nhân và cặp quiz trước/sau cần API, cấu trúc dữ liệu, quyền truy cập và bài kiểm thử riêng. Nếu host rời trận, bản hiện tại chưa có bằng chứng hỗ trợ chuyển host an toàn.

## Data ownership

| **Dữ liệu** | **Nguồn sự thật** | **Thời điểm cập nhật** | **Kiểm tra** |
| --- | --- | --- | --- |
| Tài khoản và hồ sơ | Firebase/Auth, Firestore và API theo thiết kế hiện có | Đăng nhập, đổi thông tin | Không lộ token hoặc UID trong UI công khai |
| --- | --- | --- | --- |
| Trạng thái trận | Host Fusion | Mỗi bước mô phỏng mạng | Client mới không tự ghi kết quả khác host |
| --- | --- | --- | --- |
| Kết quả trận | API báo cáo từ host sau khi trận kết thúc | Một lần cho mỗi match ID | Gửi lặp không tạo hai trận trong lịch sử |
| --- | --- | --- | --- |
| Quiz | API học tập | Sau mỗi lần nộp bài | Có mã phiên, câu hỏi, lựa chọn và đáp án chấm |
| --- | --- | --- | --- |
| Cài đặt cá nhân | Máy người chơi hoặc hồ sơ tùy cách triển khai | Khi người dùng đổi cài đặt | Mở lại game vẫn giữ lựa chọn |
| --- | --- | --- | --- |

**Báo cáo trận tối thiểu đề nghị** gồm match ID, thời điểm bắt đầu/kết thúc, map/build version, số người mỗi vai, đội thắng, lý do kết thúc và danh sách người chơi đã tham gia. Nếu cần phân tích cân bằng, thêm thời gian từng giai đoạn, số lần chuyển hóa và số task hoàn thành. Không lấy một số thống kê cục bộ chưa đồng bộ để điền vào hồ sơ vĩnh viễn.

**Khi lưu lỗi:** màn kết quả vẫn hiện cho người chơi dựa trên trạng thái host, nhưng phải đánh dấu lưu thất bại và thử gửi lại theo chính sách có giới hạn. Tránh cho client tự sửa đội thắng trong request. Nếu host rời trước khi gửi, thống kê được đánh dấu thiếu dữ liệu thay vì điền kết quả suy đoán.

# AI and balancing

Trò chơi không cần bot đối kháng để đạt vòng chơi chính. Các NPC/robot trong repo là hệ bổ trợ và chỉ đưa vào bản chính nếu mục tiêu, đường đi và quyền điều khiển phù hợp DCA. Gemini hiện phục vụ sinh câu hỏi; không dùng câu trả lời AI tự sinh làm bằng chứng khoa học hoặc kết quả học tập chưa kiểm duyệt. Cân bằng trận đo bằng thời lượng từng giai đoạn, tỷ lệ thắng theo vai, số lần chuyển hóa và số trận kẹt nhiệm vụ.

## Optional NPC behavior

Robot/NPC, nếu được chọn cho bản demo, cần một nhiệm vụ rõ ràng trong vòng chơi và một tập trạng thái đủ nhỏ: tuần tra → phát hiện → tiếp cận → xử lý mục tiêu → quay lại tuần tra. Host quyết định mục tiêu và đường đi; client chỉ hiển thị. Phải xác định nó có được tác động lên Survivor, DCA hay Infected, vì một robot bắt nhầm đồng đội sẽ phá định nghĩa hai đội ở mục 3. Bản GDD không gán sẵn cho robot nhiệm vụ cách ly như tính năng hoàn thành khi chưa có playtest.

## Balancing method

| **Chỉ số cần đo** | **Vì sao cần** | **Ngưỡng cảnh báo ban đầu để thảo luận** |
| --- | --- | --- |
| Thời lượng trận | Biết ba giai đoạn có để đủ thời gian sơ tán không | Nhiều trận hết giờ ngay ở giai đoạn 1 hoặc 2 |
| --- | --- | --- |
| Thời gian từng giai đoạn | Tìm task gây nghẽn | Một task chiếm phần lớn thời gian pha |
| --- | --- | --- |
| Tỷ lệ thắng theo quy mô phòng | Phát hiện 4 người và 6 người khác nhau quá nhiều | Một đội thắng gần như mọi trận ở một quy mô |
| --- | --- | --- |
| Số lần người chơi không biết làm gì | Đo chất lượng hướng dẫn | Người mới phải hỏi người hướng dẫn liên tục |
| --- | --- | --- |
| Số trận bị kẹt hoặc hủy | Đo độ ổn định | Có bất kỳ tình huống không thể kết thúc hợp lệ |
| --- | --- | --- |

Các ngưỡng này là câu hỏi phân tích, chưa phải tiêu chí đạt đã được thầy cô phê duyệt. Mỗi đợt thử cần ghi phiên bản build, số người, vai, người thắng, lý do, thời lượng và ghi chú. Khi đổi thông số, so sánh các trận cùng điều kiện để tránh kết luận từ một trường hợp cá biệt.

## Gemini and question quality

Gemini được dùng để hỗ trợ tạo câu hỏi nháp. Hệ thống cần kiểm tra cấu trúc câu, số lựa chọn và đáp án trước khi lưu; quản trị viên chịu trách nhiệm nội dung sau cùng. Nếu nhóm muốn tạo nhận xét cuối trận bằng AI, nhận xét chỉ nên diễn giải sự kiện đã được lưu, không tự thêm thông tin sức khỏe hoặc kết luận giáo dục không có dữ liệu.

# New version screen

Ngoài phạm vi phiên bản báo cáo.

# Premium version

Ngoài phạm vi phiên bản báo cáo.

# Appendix A - Evaluation plan

**Mục tiêu đánh giá** là kiểm tra người chơi hiểu luật, phối hợp được và hoàn tất một trận. Sau đó mới đánh giá kiến thức: dùng câu hỏi cùng chủ đề trước/sau với cách diễn đạt khác nhau, lưu mã câu hỏi và câu trả lời, so sánh tỷ lệ đúng theo người. Cần khảo sát hoặc quan sát hành vi để giải thích thay đổi; điểm quiz đơn lẻ không chứng minh tác động giáo dục. Thông số mẫu thử và kết quả chỉ điền sau khi nhóm thực hiện playtest.

## Playtest questions

| **Câu hỏi** | **Cách thu dữ liệu** | **Cách dùng kết quả** |
| --- | --- | --- |
| Người mới có hiểu mục tiêu đội không? | Hỏi trước khi giải thích, ghi câu trả lời ngắn | Sửa màn giới thiệu vai nếu đa số nhầm điều kiện thắng |
| --- | --- | --- |
| Có đoạn nào không biết đi đâu? | Quan sát và đánh dấu thời điểm người chơi dừng quá lâu | Sửa hướng dẫn, marker hoặc thiết kế map |
| --- | --- | --- |
| Giai đoạn nào chiếm nhiều thời gian? | Log thời điểm bắt đầu/kết thúc từng pha | Giảm task hoặc làm rõ bước ở pha nghẽn |
| --- | --- | --- |
| Người chơi có sử dụng thông tin của DCA không? | Ghi vài lần DCA cảnh báo và hành động của đội | Điều chỉnh UI camera/voice và ngôn ngữ gọi vị trí |
| --- | --- | --- |
| Infected có tạo áp lực nhưng vẫn có cơ hội bị đối phó không? | Số lần gục, cứu, chuyển hóa; phỏng vấn hai đội | Chỉnh skill, cửa và vị trí spawn |
| --- | --- | --- |

## Reporting results honestly

Buổi thử cần nêu số người tham gia, số trận hợp lệ, vai đã chơi, số bài quiz trước/sau đủ cặp và số lượt lỗi kết nối. Nếu chỉ có vài người, trình bày như thử nghiệm khả dụng; không suy rộng thành hiệu quả giáo dục. Dữ liệu thiếu hoặc câu hỏi không hợp lệ phải được nêu rõ và loại khỏi phép so sánh tương ứng.

# Appendix B - Implementation status and acceptance criteria

| **Mục** | **Bằng chứng hiện có** | **Việc cần xác nhận trước demo** |
| --- | --- | --- |
| Phòng, phân vai, voice | Có code lobby, RoleAssigner, Fusion, Vivox | 4–6 máy vào cùng phòng, đúng tỷ lệ vai |
| --- | --- | --- |
| Trận 15 phút, ba giai đoạn, sơ tán | Có MatchFlowManager và ExtractionZone | Gắn component và task vào scene build; chạy hết trận cả hai kết quả |
| --- | --- | --- |
| Máy phát, tủ điện, cửa mật mã phép tính, hóa chất | Có script từng nhiệm vụ | Kiểm tra quyền vai, host xác nhận, task không kẹt |
| --- | --- | --- |
| Infected tiến hóa | Có bảng 60/150/260 và skill | Thống nhất khóa cấp theo phút hoặc giai đoạn; playtest EXP |
| --- | --- | --- |
| Quiz và web | Có API quiz, ngân hàng câu hỏi, web quản trị | Ghép trước/sau trận, lưu kết quả theo trận, duyệt câu hỏi |
| --- | --- | --- |
| Báo cáo trận | Chỉ thấy thống kê cục bộ và dữ liệu seed | Tạo endpoint, lưu kết quả thật, hiển thị màn kết quả |
| --- | --- | --- |

## Definition of done for the report build

**Một tính năng được ghi “đã triển khai”** khi có đủ ba bằng chứng: mã hiện hữu, component/prefab được gắn trong scene build, và thao tác thành công trong build chạy tối thiểu hai máy nếu là tính năng mạng. Chỉ có class C# hoặc chỉ có ảnh UI chưa đủ. Với web/API, cần request thành công với tài khoản có quyền phù hợp và dữ liệu lưu thật. Khi chứng minh một tính năng, ghi commit hoặc build version để thầy cô đối chiếu.

| **Mốc nghiệm thu** | **Thử nghiệm cụ thể** | **Dấu hiệu đạt** |
| --- | --- | --- |
| Tạo phòng | Host tạo mã, ba client nhập và vào | Cùng thấy danh sách người và map |
| --- | --- | --- |
| Vào trận | Host bắt đầu sau khi mọi người sẵn sàng | Mỗi máy nhận một vai, HUD và vị trí đúng |
| --- | --- | --- |
| Qua giai đoạn | Làm đủ task ở mỗi pha | Mọi máy thấy cùng tên pha và task mới |
| --- | --- | --- |
| Hai kiểu thua | Để hết giờ; cho mọi Survivor gục | Lý do trên màn cuối khớp sự kiện |
| --- | --- | --- |
| Một kiểu thắng | Tạo và mang mẫu vào vùng | Host/client cùng hiện Ngăn Dịch thắng |
| --- | --- | --- |
| Không kẹt | Người mang mẫu gục, nhập sai mã, trạm hết lượt | Vẫn có đường hợp lệ để chơi tiếp hoặc kết thúc |
| --- | --- | --- |
| Dữ liệu | Kết thúc trận và làm quiz | API có đúng một bản ghi theo match ID |
| --- | --- | --- |

# Appendix C - Submission checklist

- - - Khóa một nhánh tích hợp và một build có thể chơi từ lobby tới màn kết quả.
        - Chụp ảnh thật từ build: lobby, một màn mỗi vai, bốn mốc trận, màn thắng/thua; bổ sung sơ đồ map.
        - Thử tối thiểu phòng 4, 5 và 6 người; ghi đúng tỷ lệ vai và thời lượng.
        - Kiểm thử mất mạng, người mang mẫu gục, nhập sai mã, sai công thức và hết giờ trong vùng sơ tán.
        - Cập nhật bảng thông số bằng giá trị scene và số đo playtest; sau đó mới chốt ngày, số phiên bản và mục lục PDF nộp thầy cô.

# Appendix D - Example match for presentation

**Tình huống minh họa, chưa phải log trận thật.** Phòng có bốn người: hai Survivor (S1, S2), một DCA và một Infected. Đây là kịch bản để nhóm tập thuyết trình, cho thấy vai nào làm gì và vì sao mỗi cơ chế tồn tại.

| **Mốc minh họa** | **Hành động** | **Câu giải thích ngắn cho giảng viên** |
| --- | --- | --- |
| 00:00 | Người chơi xem vai và mục tiêu | Hai đội có điều kiện thắng khác nhau nhưng cùng nhìn một đồng hồ |
| --- | --- | --- |
| 01:00 | S1 tìm nhiên liệu, S2 sửa tủ điện; DCA chỉ đường | Nhiệm vụ song song tạo phối hợp, không buộc cả đội đứng xem một người |
| --- | --- | --- |
| 03:30 | Infected phục kích S1 gần máy phát; S2 phải quyết định cứu hay làm nốt task | Mỗi lần gián đoạn tạo đánh đổi giữa thời gian và nhân lực |
| --- | --- | --- |
| 05:00 | Điện được khôi phục; nhiệm vụ chuyển sang Kho Mật | Hoàn thành pha đổi mục tiêu cho cả hai đội |
| --- | --- | --- |
| 07:30 | DCA đọc gợi ý, S1 nhập mã, S2 canh hành lang | Thông tin phân bố giữa vai và cần trao đổi |
| --- | --- | --- |
| 10:30 | Nhóm đọc phiếu và pha đúng ba mẫu | Nhiệm vụ giải đố dẫn tới vật phẩm mục tiêu của trận |
| --- | --- | --- |

| **Mốc minh họa** | **Hành động** | **Câu giải thích ngắn cho giảng viên** |
| --- | --- | --- |
| 13:00 | S1 cầm mẫu chạy tới vùng sơ tán, S2 mở đường | Cao trào từ giải task chuyển thành bảo vệ người mang mẫu |
| --- | --- | --- |
| 14:20 | S1 đứng đủ thời gian trong vùng; màn kết quả hiện lý do thắng | Điều kiện thắng có thể quan sát và kiểm chứng |
| --- | --- | --- |

Nếu demo thực tế không theo kịch bản này, nhóm nên trình bày trận thật và giải thích các quyết định đã xảy ra. Không dùng mốc thời gian minh họa làm số liệu hiệu năng hoặc độ cân bằng.

# Appendix E - Terms and document consistency

| **Từ dùng trong GDD** | **Nghĩa thống nhất** | **Tránh nhầm với** |
| --- | --- | --- |
| Ngăn Dịch | Đội gồm Survivor và DCA | DCA là phe thứ ba độc lập |
| --- | --- | --- |
| Dịch Bệnh | Đội Infected đầu trận và người đã chuyển hóa | NPC trung lập hoặc chỉ hiệu ứng bệnh |
| --- | --- | --- |
| Giai đoạn | Một phần của tiến trình trận có nhóm task riêng | Một scene Unity khác |
| --- | --- | --- |
| Task | Vật thể/nhiệm vụ có điều kiện hoàn thành | Quiz học tập ngoài trận |
| --- | --- | --- |
| Mẫu Vaccine Gốc | Vật phẩm mục tiêu cần chuyển giao trong bối cảnh giả tưởng | Vật phẩm cứu người hoặc quy trình vaccine thực tế |
| --- | --- | --- |
| Vùng sơ tán | Vùng tích tiến độ khi người giữ mẫu hợp lệ ở trong | Một nút thắng ngay khi bước vào |
| --- | --- | --- |
| Chuyển hóa | Người chơi đổi từ Survivor sang Infected sau luật gục | Hồi sinh bình thường |
| --- | --- | --- |

Trước khi nộp, đối chiếu bảng thuật ngữ này với UI, lời thoại, SRS và video. Nếu nhóm đổi tên một cơ chế, sửa đồng thời mọi tài liệu để người đọc không tưởng là hai tính năng khác nhau.