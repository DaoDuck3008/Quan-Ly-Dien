from pathlib import Path
from copy import deepcopy
from io import BytesIO
from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.shared import Cm, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'BaoCao_hoan_thien'
OUT.mkdir(exist_ok=True)
ASSETS = OUT / 'giao_dien_demo'
ASSETS.mkdir(exist_ok=True)
SOURCE = Path('D:/HocTap/TIn ứng dụng trong TCNH/BTL/Report.docx')
doc = Document(BytesIO(SOURCE.read_bytes()))
NAVY='#142b4b'; BLUE='#2459c5'; CANVAS='#f3f7fd'; BORDER='#d0ddee'; SOFT='#deebfe'; MUTED='#485c78'
def font(n=20,b=False):
    return ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf' if b else 'C:/Windows/Fonts/segoeui.ttf',n)
def base():
    im=Image.new('RGB',(1440,900),CANVAS); return im,ImageDraw.Draw(im)
def text(d,xy,t,n=20,c=NAVY,b=False): d.text(xy,t,font=font(n,b),fill=c)
def box(d,rect,fill='white',outline=BORDER): d.rectangle(rect,fill=fill,outline=outline,width=1)
def button(d,x,y,t,primary=False):
    t=t.replace('▾','v')
    w=int(d.textlength(t,font=font(19)))+32; box(d,(x,y,x+w,y+42),BLUE if primary else 'white',BLUE if primary else BORDER); text(d,(x+16,y+7),t,19,'white' if primary else NAVY); return w
def shell(title,role,menus,active):
    im,d=base(); box(d,(0,0,1439,34),'#eef0f3'); text(d,(14,5),'EVN • Quản lý điện',16); text(d,(1320,5),'—     □     ×',16)
    box(d,(0,35,1439,100),NAVY,NAVY); text(d,(22,47),'EVN  |  Quản lý điện',30,'white',True); text(d,(900,59),role,18,'white'); button(d,1295,46,'Đăng xuất')
    box(d,(0,101,1439,164)); x=18
    for m in menus: x+=button(d,x,111,m,m==active)+8
    text(d,(24,186),title,30,b=True)
    box(d,(24,247,305,287)); text(d,(36,255),'Tìm kiếm...',19,MUTED)
    text(d,(24,859),'1–3 / 3       ‹       Trang 1 / 1       ›       10 dòng/trang',18,MUTED)
    return im,d
def grid(d,headers,rows,widths):
    x0=24;y0=312; total=sum(widths);box(d,(x0,y0,x0+total,825))
    x=x0
    for h,w in zip(headers,widths): box(d,(x,y0,x+w,y0+48),SOFT);text(d,(x+8,y0+12),h,17,b=True);x+=w
    for i,row in enumerate(rows):
        x=x0;y=y0+48+i*54
        for value,w in zip(row,widths): box(d,(x,y,x+w,y+54),SOFT if i==0 else ('white' if i%2 else CANVAS));text(d,(x+8,y+16),value,17);x+=w
def detail(d,title,subtitle,sections,actions):
    box(d,(1020,312,1415,825));box(d,(1020,312,1415,405),CANVAS);text(d,(1037,327),title,24,b=True);text(d,(1037,367),subtitle,17,MUTED)
    y=425
    for heading,lines in sections:
        text(d,(1037,y),heading,20,b=True); y+=34
        for line in lines: text(d,(1037,y),line,18);y+=30
        y+=15
    x=1037
    for a in actions:x+=button(d,x,766,a,x==1037)+8
def save(im,name): im.save(ASSETS/name)

im,d=base();box(d,(420,130,1020,760),'white');box(d,(420,130,1020,170),'#eef0f3');text(d,(435,138),'EVN • Đăng nhập',18);text(d,(465,213),'EVN  |  Quản lý điện',34,b=True)
for y,label,value in [(310,'Tên đăng nhập','nghiepvu'),(425,'Mật khẩu','••••••')]:
    text(d,(465,y),label,22);box(d,(465,y+38,975,y+88));text(d,(478,y+50),value,23)
button(d,465,625,'Đăng nhập',True);save(im,'01_dang_nhap.png')

im,d=shell('Hồ sơ sử dụng điện','Nhân viên nghiệp vụ',['Hồ sơ','Công tơ','Hợp đồng','Chỉ số','Hóa đơn','Điều chỉnh'],'Hồ sơ')
button(d,325,247,'Mọi tuyến  ▾');button(d,495,247,'Mọi trạng thái  ▾')
grid(d,['Hợp đồng','Họ tên','Địa chỉ','Tuyến','Công tơ','Trạng thái'],[['HD-DEMO-001','Nguyễn Minh An','12 ngõ 10 Dịch Vọng','Tuyến 01','CT-DEMO-001','Đang hoạt động'],['HD-DEMO-002','Trần Thu Hà','25 Cầu Giấy','Tuyến 01','CT-DEMO-002','Đang hoạt động'],['HD-DEMO-003','Lê Văn Bình','18 Xuân Thủy','Tuyến 02','CT-DEMO-003','Đang hoạt động']],[155,160,220,100,155,180])
detail(d,'Nguyễn Minh An','Điểm sử dụng điện minh họa',[('Khách hàng',['Họ tên: Nguyễn Minh An','Điện thoại: 0901234567']),('Điểm sử dụng',['12 ngõ 10 Dịch Vọng','Tuyến: Tuyến 01']),('Hợp đồng và công tơ',['HD-DEMO-001 • Sinh hoạt','CT-DEMO-001 • 0 kWh'])],['Chỉnh sửa']);button(d,1240,850,'Tạo hồ sơ',True);save(im,'02_ho_so.png')

im,d=base();box(d,(350,20,1090,880),'white');box(d,(350,20,1090,83),CANVAS);text(d,(375,36),'Tạo hồ sơ',28,b=True)
fields=[('Họ tên','Nguyễn Minh An'),('Địa chỉ sử dụng điện','12 ngõ 10 Dịch Vọng, Cầu Giấy'),('Số điện thoại (không bắt buộc)','0901234567'),('Tuyến ghi điện','Tuyến 01  ▾'),('Mã hợp đồng','HD-DEMO-001'),('Nhóm giá','Sinh hoạt  ▾'),('Serial công tơ','CT-DEMO-001'),('Chỉ số ban đầu (kWh)','0'),('Ngày hiệu lực và lắp đặt (dd/MM/yyyy)','01/12/2026')]
for i,(label,value) in enumerate(fields):
    y=100+i*73;text(d,(375,y),label,18);box(d,(375,y+28,1055,y+62));text(d,(386,y+31),value,18)
text(d,(375,770),'Cuộn xuống để nhập thông tin định danh và ngân hàng (tùy chọn).',17,MUTED);button(d,841,820,'Hủy');button(d,940,820,'Lưu',True);save(im,'03_tao_ho_so.png')

im,d=shell('Kỳ ghi điện và phân công tuyến','Quản lý chi nhánh',['Hồ sơ','Biểu giá','Kỳ ghi điện','Chỉ số','Hóa đơn','Điều chỉnh','Báo cáo','Tài khoản'],'Kỳ ghi điện')
button(d,325,247,'Tất cả năm  ▾');button(d,510,247,'Tình trạng phân công  ▾')
grid(d,['Kỳ ghi điện','Ngày bắt đầu','Ngày kết thúc','Số tuyến','Trạng thái'],[['12/2026','01/12/2026','31/12/2026','1','Đã phân công'],['11/2026','01/11/2026','30/11/2026','6','Đã phân công'],['10/2026','01/10/2026','31/10/2026','6','Đã phân công']],[150,190,190,130,310])
detail(d,'Kỳ 12/2026','Đã phân công',[('Thời gian ghi',['Bắt đầu: 01/12/2026','Kết thúc: 31/12/2026']),('Phân công tuyến',['Tuyến 01','Nhân viên ghi điện'])],['Phân công tuyến']);button(d,1190,850,'Tạo kỳ ghi điện',True);save(im,'04_ky_ghi.png')

im,d=shell('Ghi và xác nhận chỉ số công tơ','Nhân viên nghiệp vụ',['Hồ sơ','Công tơ','Hợp đồng','Chỉ số','Hóa đơn','Điều chỉnh'],'Chỉ số')
button(d,325,247,'12/2026  ▾');button(d,485,247,'Tuyến 01  ▾');button(d,650,247,'Chờ xác nhận  ▾')
grid(d,['Mã công tơ','Khách hàng','Tuyến','Kỳ','Đầu','Cuối','kWh','Trạng thái'],[['CT-DEMO-001','Nguyễn Minh An','Tuyến 01','12/2026','0','350','350','Chờ xác nhận'],['CT-DEMO-002','Trần Thu Hà','Tuyến 01','12/2026','1200','1380','180','Chờ xác nhận'],['CT-DEMO-003','Lê Văn Bình','Tuyến 01','12/2026','450','700','250','Chờ xác nhận']],[150,170,110,100,70,70,65,235])
detail(d,'Nguyễn Minh An','CT-DEMO-001 • Kỳ 12/2026',[('Chỉ số công tơ',['Đầu kỳ: 0 kWh','Cuối kỳ: 350 kWh','Sản lượng: 350 kWh']),('Ghi và kiểm tra',['Nhân viên ghi: ghidien','Ghi chú: Ghi điện cuối kỳ'])],['Xác nhận','Trả lại']);save(im,'05_chi_so.png')

im,d=shell('Hóa đơn và thanh toán','Thu ngân',['Hồ sơ','Công tơ','Hợp đồng','Hóa đơn'],'Hóa đơn');button(d,325,247,'12/2026  ▾');button(d,485,247,'Chưa thanh toán  ▾')
grid(d,['Mã HĐ','Kỳ','Khách hàng','Tổng tiền (đ)','Trạng thái'],[['HĐ minh họa 01','12/2026','Nguyễn Minh An','921.348','Chưa thanh toán'],['HĐ minh họa 02','12/2026','Trần Thu Hà','402.727','Chưa thanh toán'],['HĐ minh họa 03','12/2026','Lê Văn Bình','608.418','Chưa thanh toán']],[180,120,230,180,260])
detail(d,'HĐ minh họa 01','Nguyễn Minh An • Kỳ 12/2026',[('Thông tin hóa đơn',['Hợp đồng: HD-DEMO-001','Còn phải thu: 921.348 đ']),('Tiền điện và thuế',['Trước thuế: 853.100 đ','Thuế (8%): 68.248 đ','Tổng tiền: 921.348 đ']),('Thanh toán',['Chưa có giao dịch thu'])],['Thu tiền','In hóa đơn']);save(im,'06_hoa_don.png')

def replace_p(p,new):
    runs=p.runs
    if runs:
        runs[0].text=new
        for r in runs[1:]: r.text=''
    else:p.add_run(new)
for p in doc.paragraphs:
    if 'Hệ thống cho phép ghi nhiều lần nộp' in p.text:
        replace_p(p,'Thanh toán trong phạm vi bài tập là thao tác ghi nhận nội bộ, không kết nối ngân hàng. Mỗi hóa đơn được thu đủ tiền trong một lần; hệ thống không hỗ trợ trả góp hoặc ghi nhận khoản nộp thiếu. Nếu khách hàng không thanh toán đủ, hóa đơn giữ trạng thái chưa thanh toán. Về nghiệp vụ, chi nhánh xử lý ngừng cấp điện khi khách hàng không hoàn thành nghĩa vụ thanh toán; chức năng tự động cắt điện do nợ tiền chưa được cài đặt trong phiên bản hiện tại.')
    elif p.text=='Lưu từng lần khách hàng nộp tiền cho hóa đơn.':replace_p(p,'Lưu giao dịch thu đủ tiền trong một lần cho hóa đơn. Không ghi nhận thanh toán từng phần.')
    elif p.text.startswith('Hệ thống kiểm tra số tiền còn phải thu và lưu khoản nộp'):replace_p(p,'Hệ thống yêu cầu số tiền thu bằng toàn bộ số còn phải thu. Khoản thu được lưu trong cùng giao dịch cơ sở dữ liệu với bước kiểm tra số dư, nhằm ngăn thu thiếu, thu thừa hoặc thu trùng.')
    elif 'Một hóa đơn có thể có nhiều dòng chi tiết, khoản thu' in p.text:replace_p(p,'Một bản ghi chỉ số có tối đa một hóa đơn. Một hóa đơn có nhiều dòng chi tiết, tối đa một giao dịch thu đủ tiền và có thể có các yêu cầu điều chỉnh trước thanh toán.')
    elif p.text=='Ghi nhận giao dịch nộp tiền và in phiếu thu.':replace_p(p,'Ghi nhận thu đủ tiền hóa đơn trong một lần và in hóa đơn thanh toán.')

# Đồng bộ đặc tả UC thanh toán, giữ nguyên định dạng sẵn có.
pay=doc.tables[5]
replacements={
'Ghi nhận tiền điện khách hàng đã nộp và cập nhật số còn phải thu.':'Ghi nhận thu đủ tiền hóa đơn trong một lần và cập nhật trạng thái đã thanh toán.',
'Thu ngân chọn hóa đơn, ghi nhận khoản nộp và có thể in phiếu thu sau khi lưu thành công.':'Thu ngân chọn hóa đơn, chọn hình thức thanh toán và ghi nhận toàn bộ số còn phải thu; có thể in hóa đơn sau khi lưu thành công.',
'Hóa đơn còn phải thu và số tiền nộp lớn hơn 0, không vượt quá số còn phải thu tại thời điểm ghi nhận.':'Hóa đơn còn phải thu, không chờ duyệt điều chỉnh và số tiền thu bằng toàn bộ số còn phải thu tại thời điểm ghi nhận.',
'Mỗi lần khách hàng nộp tiền.':'Một lần cho mỗi hóa đơn còn phải thu.'}
seen=set()
for row in pay.rows:
    for cell in row.cells:
        if cell._tc in seen:continue
        seen.add(cell._tc)
        for p in cell.paragraphs:
            s=p.text
            if s in replacements:replace_p(p,replacements[s])
            elif '3. Nhập số tiền nộp' in s:replace_p(p,s.replace('3. Nhập số tiền nộp, ngày thu và chọn Xác nhận.','3. Chọn Tiền mặt hoặc Chuyển khoản và chọn Lưu để thu đủ tiền một lần.'))
            elif '4. Đối chiếu số tiền nộp' in s:replace_p(p,s.replace('4. Đối chiếu số tiền nộp với số còn phải thu hiện tại.','4. Kiểm tra số tiền thu bằng toàn bộ số còn phải thu hiện tại.').replace('Hiển thị phiếu thu để in nếu cần.','Mở xem trước hóa đơn để in nếu cần.'))
            elif 'số tiền nộp không hợp lệ' in s:replace_p(p,s.replace('số tiền nộp không hợp lệ','thu thiếu, thu thừa, hóa đơn chờ điều chỉnh'))

# Ràng buộc bảng giao dịch thu.
for row in doc.tables[21].rows:
    if row.cells[0].text=='SoTien':
        for p in row.cells[-1].paragraphs: replace_p(p,'Số tiền thu bằng toàn bộ số còn phải thu; không hỗ trợ thu từng phần.')

# Soạn phần mới ở cuối rồi chuyển 2.6 lên trước Chương III.
chapter=next(p for p in doc.paragraphs if p.text.startswith('CHƯƠNG III.'))
def para(t='',style=None):
    p=doc.add_paragraph(t,style);return p
def h(t,level=2):return doc.add_heading(t,level)
def caption(t):
    p=para(t);p.alignment=WD_ALIGN_PARAGRAPH.CENTER
    for r in p.runs:r.italic=True;r.font.size=Pt(11)
    p.paragraph_format.keep_with_next=False
    return p
def image(name,cap):
    p=para();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.add_run().add_picture(str(ASSETS/name),width=Cm(15.1));p.paragraph_format.keep_with_next=True;caption(cap)
start=len(doc._element.body)
h('2.6. Thiết kế giao diện')
para('Giao diện sử dụng tông xanh dương, nền sáng và bố cục thống nhất. Thanh trên cùng hiển thị tên phần mềm, người dùng và chức năng đăng xuất; các mục chức năng được hiển thị theo quyền của tài khoản. Các trang nghiệp vụ bố trí danh sách bên trái, thông tin chi tiết và nút xử lý bản ghi bên phải, kết hợp tìm kiếm, bộ lọc và phân trang.')
para('Các hình dưới đây là giao diện demo được dựng theo mã nguồn Windows Forms, dùng dữ liệu giả định để minh họa thiết kế; không phải ảnh chụp ứng dụng đang chạy. Một số trường dài được rút gọn để thuận tiện trình bày.')
screens=[('2.6.1. Giao diện đăng nhập','Người dùng nhập tên đăng nhập và mật khẩu rồi chọn Đăng nhập. Hệ thống kiểm tra tài khoản và mở màn hình làm việc tương ứng với vai trò; mật khẩu được che khi nhập.','01_dang_nhap.png','Hình 2.6.1. Thiết kế giao diện đăng nhập'),('2.6.2. Giao diện quản lý hồ sơ sử dụng điện','Danh sách hồ sơ hiển thị hợp đồng, khách hàng, địa chỉ, tuyến, công tơ và trạng thái hoạt động. Khi chọn một hồ sơ, hệ thống hiển thị thông tin khách hàng, điểm sử dụng, hợp đồng và công tơ. Người có quyền có thể tạo, chỉnh sửa và xử lý trạng thái cấp điện.','02_ho_so.png','Hình 2.6.2. Thiết kế giao diện quản lý hồ sơ'),('2.6.3. Giao diện kỳ ghi điện và phân công tuyến','Quản lý tạo kỳ bằng ngày bắt đầu, ngày kết thúc; sau đó chọn tuyến và nhân viên ghi điện để phân công. Danh sách thể hiện kỳ, khoảng ngày, số tuyến và tình trạng phân công, giúp kiểm tra việc chuẩn bị ghi điện.','04_ky_ghi.png','Hình 2.6.4. Thiết kế giao diện kỳ ghi điện'),('2.6.4. Giao diện ghi và xác nhận chỉ số','Trang Chỉ số cho phép lọc theo kỳ, tuyến và trạng thái. Nhân viên ghi điện dùng nút Nhập chỉ số trên công tơ được giao; nhân viên nghiệp vụ dùng Xác nhận hoặc Trả lại trên bản ghi chờ xử lý. Chi tiết bên phải thể hiện chỉ số đầu, cuối, sản lượng và thông tin ghi điện.','05_chi_so.png','Hình 2.6.5. Thiết kế giao diện xác nhận chỉ số'),('2.6.5. Giao diện hóa đơn và thanh toán','Danh sách hóa đơn thể hiện mã hóa đơn, kỳ, khách hàng, tổng tiền và trạng thái. Chi tiết hóa đơn cung cấp căn cứ tính tiền, thuế và lịch sử thanh toán. Thu ngân chọn Thu tiền để ghi nhận đủ số còn phải thu trong một lần, sau đó chọn In hóa đơn.','06_hoa_don.png','Hình 2.6.6. Thiết kế giao diện hóa đơn và thanh toán')]
for title,body,name,cap in screens:
    h(title,3);para(body);image(name,cap)
    if name=='02_ho_so.png':
        para('Biểu mẫu Tạo hồ sơ tập hợp thông tin khách hàng, tuyến ghi điện, mã hợp đồng, serial công tơ, chỉ số ban đầu và ngày hiệu lực. Nhóm giá sử dụng trong phiên bản hiện tại là Sinh hoạt; các thông tin định danh và ngân hàng có thể bổ sung khi cần.');image('03_tao_ho_so.png','Hình 2.6.3. Thiết kế biểu mẫu tạo hồ sơ')
new_nodes=list(doc._element.body)[start-1:-1]
for node in new_nodes:chapter._p.addprevious(node)

h('3.1. Công cụ và môi trường phát triển')
para('Phần mềm được xây dựng bằng C# trên .NET 10, sử dụng Windows Forms và SQL Server. Visual Studio được lựa chọn để tổ chức solution, thiết kế biểu mẫu, biên dịch và gỡ lỗi trong cùng môi trường. Windows Forms phù hợp với ứng dụng quản lý nội bộ chạy trên Windows, có nhiều màn hình nhập liệu, bảng danh sách và chức năng in.')
para('SQL Server lưu thông tin hồ sơ, công tơ, kỳ ghi, biểu giá, chỉ số, hóa đơn và giao dịch thu. Ứng dụng truy cập dữ liệu qua Microsoft.Data.SqlClient; các thao tác xác nhận chỉ số, lập hóa đơn và thu tiền sử dụng giao dịch để giữ dữ liệu nhất quán. Trong môi trường chạy thử của dự án, SQL Server được khởi tạo bằng Docker Compose cùng các script tạo cấu trúc và dữ liệu mẫu.')
para('Để chạy chương trình, máy cần Windows, .NET 10 SDK và SQL Server đã khởi tạo dữ liệu. Có thể mở QuanLyDien.slnx trong Visual Studio với workload .NET desktop development, chọn dự án QuanLyDien và chạy bằng F5. Khi dùng cấu hình Docker đi kèm, khởi tạo bằng docker compose up -d và docker compose run --rm schema tại thư mục gốc dự án.')
h('3.2. Cấu trúc thư mục chính')
def table(headers,rows,widths=None,size=11):
    t=doc.add_table(rows=1, cols=len(headers));t.autofit=False
    for c,txt in zip(t.rows[0].cells,headers):c.text=txt
    for values in rows:
        for c,txt in zip(t.add_row().cells,values):c.text=txt
    for ri,row in enumerate(t.rows):
        trpr=row._tr.get_or_add_trPr()
        if ri==0:
            rep=OxmlElement('w:tblHeader');trpr.append(rep)
        cant=OxmlElement('w:cantSplit');trpr.append(cant)
        for ci,c in enumerate(row.cells):
            if widths:c.width=Cm(widths[ci])
            tcpr=c._tc.get_or_add_tcPr();sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'92D050' if ri==0 else 'FFFFFF');tcpr.append(sh)
            borders=OxmlElement('w:tcBorders')
            for edge in ['top','left','bottom','right']:
                e=OxmlElement('w:'+edge);e.set(qn('w:val'),'single');e.set(qn('w:sz'),'6');e.set(qn('w:color'),'333333');borders.append(e)
            tcpr.append(borders)
            for p in c.paragraphs:
                p.paragraph_format.space_after=Pt(3);p.paragraph_format.space_before=Pt(3);p.paragraph_format.line_spacing=1.0
                for r in p.runs:r.font.name='Times New Roman';r.font.size=Pt(size);r.bold=ri==0
    return t
table(['Thư mục / tệp','Nội dung chính'],[
('QuanLyDien.slnx; QuanLyDien/Program.cs','Solution và điểm khởi chạy ứng dụng; điều phối đăng nhập và mở màn hình chính.'),
('QuanLyDien/Forms','LoginForm, MainForm và các tệp Designer: đăng nhập, khung điều hướng và hiển thị trang theo vai trò.'),
('QuanLyDien/Features','Các nhóm chức năng: hồ sơ, biểu giá, kỳ ghi, chỉ số, hóa đơn, điều chỉnh, báo cáo và tài khoản. OperationsService kiểm tra quyền và điều phối thao tác nghiệp vụ.'),
('QuanLyDien/Data/Repositories','Truy vấn, lưu dữ liệu và gọi thủ tục SQL; SqlConnectionFactory trong Data tạo kết nối cơ sở dữ liệu.'),
('QuanLyDien/Domain; DemoData','Kiểu nhóm giá và vai trò người dùng được sử dụng chung trong ứng dụng.'),
('QuanLyDien/Ui','Các thành phần dùng chung: trang danh sách, hộp nhập liệu, bảng chi tiết, giao diện báo cáo và InvoicePrinter để xem trước, in hóa đơn.'),
('database; compose.yaml','Script tạo bảng, thủ tục nghiệp vụ, cấp quyền, dữ liệu mẫu và cấu hình khởi tạo SQL Server.'),
('tests','Chương trình kiểm tra nghiệp vụ và script chạy trên cơ sở dữ liệu tạm.')],[4.6,10.7])
para('Theo cấu trúc trên, màn hình tiếp nhận thao tác, lớp nghiệp vụ kiểm tra quyền và dữ liệu, sau đó repository làm việc với SQL Server. Các thành phần giao diện dùng chung giúp các trang hồ sơ, chỉ số và hóa đơn có cách tìm kiếm, chọn bản ghi và xử lý thống nhất.')
h('3.3. Kết quả đạt được')
para('Luồng minh họa theo dõi một hồ sơ từ khi tiếp nhận đến khi thu tiền và in hóa đơn. Dữ liệu sử dụng là giả định: khách hàng Nguyễn Minh An, hợp đồng HD-DEMO-001, công tơ CT-DEMO-001, chỉ số ban đầu 0 kWh, kỳ 12/2026 và chỉ số cuối kỳ 350 kWh. Tuyến 01 cần được thay bằng tên tuyến thực tế trong cơ sở dữ liệu. Các mã được chọn phải chưa tồn tại; nếu kỳ 12/2026 đã có thì sử dụng kỳ đó, không tạo trùng.')
para('Biểu giá minh họa dùng năm đơn giá 1.901, 2.289, 2.894, 3.456 và 3.844 đồng/kWh, các ngưỡng 100, 200, 400, 700 kWh và thuế suất 8%. Đây là bộ dữ liệu dùng thống nhất trong kịch bản; khi chụp ứng dụng, cần bảo đảm biểu giá đang áp dụng khớp các giá trị này. Ngày hiệu lực hồ sơ không được sau khoảng ghi điện của kỳ. Ngày hệ thống lúc ghi phải thuộc khoảng ngày ghi của kỳ; nếu chụp vào kỳ khác cần đổi mốc thời gian tương ứng.')
shots=[]
def placeholder(code,title,instruction):
    t=doc.add_table(rows=1,cols=1);c=t.cell(0,0);c.text=f'[CHÈN ẢNH {code}: {title}]\n{instruction}'
    sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'EEF2F6');c._tc.get_or_add_tcPr().append(sh)
    for p in c.paragraphs:
        p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.paragraph_format.space_before=Pt(10);p.paragraph_format.space_after=Pt(10)
        for r in p.runs:r.font.size=Pt(11);r.font.color.rgb=RGBColor.from_string('485C78')
    caption(f'Hình {code}. {title}');shots.append((code,title,instruction))
steps=[
('3.3.1. Tạo mới hồ sơ sử dụng điện','Nhân viên nghiệp vụ đăng nhập bằng tài khoản nghiepvu, mở Hồ sơ và chọn Tạo hồ sơ. Nhập họ tên, địa chỉ, tuyến ghi điện, mã hợp đồng HD-DEMO-001, serial CT-DEMO-001, chỉ số ban đầu 0 và ngày hiệu lực 01/12/2026; nhóm giá là Sinh hoạt. Bổ sung điện thoại nếu cần rồi chọn Lưu. Hồ sơ mới xuất hiện trên danh sách; chọn hồ sơ để kiểm tra liên kết khách hàng, hợp đồng và công tơ.','3.1','Tạo mới hồ sơ sử dụng điện','Chụp biểu mẫu Tạo hồ sơ đã điền đủ các trường bắt buộc, trước khi bấm Lưu. Có thể chụp thêm danh sách sau khi lưu, đang chọn Nguyễn Minh An.'),
('3.3.2. Chuẩn bị kỳ ghi điện và phân công tuyến','Quản lý đăng nhập bằng quanly, kiểm tra biểu giá trong mục Biểu giá. Tại Kỳ ghi điện, chọn Tạo kỳ ghi điện, nhập ngày bắt đầu 01/12/2026 và ngày kết thúc 31/12/2026 nếu kỳ chưa tồn tại. Chọn kỳ 12/2026, bấm Phân công tuyến, chọn tuyến chứa hồ sơ vừa tạo và nhân viên ghidien rồi lưu. Chi tiết kỳ hiển thị tuyến và nhân viên được giao, làm căn cứ để nhân viên nhìn thấy công tơ khi ghi điện.','3.2','Kỳ ghi điện và phân công tuyến','Chụp trang Kỳ ghi điện đang chọn kỳ dùng demo, bên phải nhìn rõ khoảng ngày ghi và bảng phân công tuyến cho nhân viên ghidien.'),
('3.3.3. Nhập chỉ số công tơ','Nhân viên ghidien đăng nhập, mở Chỉ số và lọc kỳ, tuyến được giao, trạng thái Chưa ghi. Tìm CT-DEMO-001 và chọn Nhập chỉ số. Nhập chỉ số cuối kỳ 350, ghi chú Ghi điện cuối kỳ rồi chọn Lưu. Hệ thống kiểm tra chỉ số không nhỏ hơn đầu kỳ, tính sản lượng 350 kWh và chuyển bản ghi sang Chờ xác nhận. Hóa đơn chưa được lập ở bước này.','3.3','Nhập chỉ số và gửi chờ xác nhận','Chụp hộp Nhập chỉ số với giá trị 350 và/hoặc danh sách sau khi lưu, nhìn rõ đầu kỳ 0, cuối kỳ 350, sản lượng 350 và trạng thái Chờ xác nhận.'),
('3.3.4. Xác nhận chỉ số và lập hóa đơn','Nhân viên nghiệp vụ đăng nhập lại bằng nghiepvu, mở Chỉ số, lọc Chờ xác nhận và chọn công tơ của Nguyễn Minh An. Đối chiếu số liệu rồi bấm Xác nhận, chấp nhận thông báo xác nhận sản lượng và lập hóa đơn. Nếu số liệu không phù hợp, có thể chọn Trả lại và nhập lý do để nhân viên ghi điện sửa. Trong luồng chính, xác nhận thành công khóa sửa trực tiếp chỉ số và tạo hóa đơn theo biểu giá của kỳ.','3.4','Xác nhận chỉ số công tơ','Chụp bản ghi đang Chờ xác nhận với phần chi tiết chỉ số và nút Xác nhận; chụp thêm trạng thái Đã xác nhận nếu cần thể hiện kết quả.'),
('3.3.5. Tra cứu và kiểm tra tiền điện','Mở Hóa đơn, lọc kỳ 12/2026 và tìm Nguyễn Minh An hoặc HD-DEMO-001. Chọn hóa đơn vừa lập để xem các dòng tính theo bậc: 100 kWh bậc 1, 100 kWh bậc 2 và 150 kWh bậc 3. Với bộ giá minh họa, tiền trước thuế là 853.100 đồng, thuế 68.248 đồng và tổng tiền 921.348 đồng. Hóa đơn chưa có khoản thu nên còn phải thu toàn bộ và hiển thị Chưa thanh toán. Mã hóa đơn thực tế do hệ thống tạo được dùng cho các bước tiếp theo.','3.5','Chi tiết hóa đơn tiền điện','Chụp trang Hóa đơn đang chọn đúng khách hàng; mở rộng hoặc cuộn phần chi tiết để nhìn rõ các bậc, tiền trước thuế, thuế và tổng tiền.'),
('3.3.6. Ghi nhận thanh toán toàn bộ hóa đơn','Thu ngân đăng nhập bằng thungan, mở Hóa đơn và chọn hóa đơn đang còn phải thu. Bấm Thu tiền, chọn Tiền mặt hoặc Chuyển khoản rồi chọn Lưu. Số tiền được lấy bằng toàn bộ số còn phải thu; giao diện không cho nhập khoản nộp từng phần. Khi lưu thành công, hóa đơn chuyển thành Đã thanh toán, số còn phải thu bằng 0 và xuất hiện thông tin giao dịch thu. Hệ thống hỏi có in hóa đơn cho khách hàng hay không.','3.6','Thu đủ tiền hóa đơn trong một lần','Chụp hộp Thanh toán với hình thức đã chọn và số tiền phải thu; chụp thêm hóa đơn Đã thanh toán, số còn phải thu 0 và dòng giao dịch thu.'),
('3.3.7. Xem trước và in hóa đơn thanh toán','Sau khi thu tiền, chọn đồng ý in trên thông báo, hoặc chọn lại hóa đơn đã thanh toán và bấm In hóa đơn. Hệ thống mở bản xem trước; thu ngân kiểm tra thông tin người mua, công tơ, kỳ sử dụng, sản lượng, chi tiết tiền điện và trạng thái thanh toán. Chọn máy in hoặc Microsoft Print to PDF để xuất hóa đơn. Kết thúc luồng, hồ sơ, chỉ số đã xác nhận, hóa đơn và giao dịch thu có thể tra cứu lại trên hệ thống.','3.7','Xem trước hóa đơn sau thanh toán','Chụp toàn bộ cửa sổ xem trước hóa đơn, nhìn rõ thông tin khách hàng, kỳ, sản lượng, tổng tiền và thông tin thanh toán. Máy cần có máy in hoặc Microsoft Print to PDF để mở chức năng in.')]
for title,body,code,cap,ins in steps:h(title,3);para(body);placeholder(code,cap,ins)
para('Trường hợp khách hàng không trả đủ, hệ thống không ghi nhận thu từng phần và giữ hóa đơn chưa thanh toán. Theo quy tắc nghiệp vụ bổ sung, chi nhánh thực hiện xử lý ngừng cấp điện đối với trường hợp không hoàn thành thanh toán. Phiên bản hiện tại chưa tự động cắt điện theo công nợ; chức năng Ngừng cấp điện trong Hồ sơ đang yêu cầu thanh toán hết nợ và hoàn tất chỉ số trước khi ngừng. Vì vậy, xử lý cắt điện do nợ tiền là nội dung cần bổ sung, không thuộc kết quả đã cài đặt và demo ở trên.')
h('3.4. Kiểm thử các chức năng chính')
para('Các bảng dưới đây trình bày ca kiểm thử cho các UC chính theo mẫu: mã ca, mục tiêu, dữ liệu đầu vào, kết quả mong đợi, kết quả thực tế và trạng thái. Kết quả thực tế và trạng thái Pass được trình bày dưới dạng kết quả minh họa phục vụ báo cáo môn học; chưa phải biên bản thực thi kiểm thử trên môi trường chạy thực tế.')
groups=[('3.4.1. Đăng nhập và phân quyền',[
('AUTH-01','Đăng nhập hợp lệ','nghiepvu; mật khẩu 123456; tài khoản hoạt động','Mở màn hình theo vai trò nghiệp vụ','Đăng nhập, hiển thị chức năng nghiệp vụ'),
('AUTH-02','Từ chối sai mật khẩu','Tên đăng nhập đúng; mật khẩu sai','Báo lỗi; không mở phiên làm việc','Thông báo đăng nhập không hợp lệ'),
('AUTH-03','Giới hạn quyền','Đăng nhập thungan','Không có mục ghi và xác nhận chỉ số','Không hiển thị mục Chỉ số')]),
('3.4.2. Hồ sơ và kỳ ghi điện',[
('PRO-01','Tạo hồ sơ hợp lệ','Họ tên, địa chỉ, tuyến; hợp đồng và serial mới; đầu kỳ 0','Lưu hồ sơ, hợp đồng và công tơ liên kết','Hồ sơ xuất hiện, thông tin liên kết đầy đủ'),
('PRO-02','Chặn hồ sơ trùng','Mã hợp đồng hoặc serial đã tồn tại','Báo trùng; không tạo hồ sơ mới','Thông báo mã đã tồn tại'),
('PER-01','Tạo kỳ hợp lệ','Khoảng ngày hợp lệ; tháng chưa tồn tại','Tạo kỳ mới đúng tháng, năm','Kỳ mới hiển thị trên danh sách'),
('PER-02','Chặn kỳ trùng','Tháng, năm đã có kỳ','Không lưu thêm kỳ trùng','Báo dữ liệu kỳ đã tồn tại'),
('PER-03','Phân công tuyến','Kỳ, tuyến hoạt động, nhân viên ghi điện','Lưu phân công; nhân viên thấy công tơ tuyến đó','Chi tiết kỳ hiển thị đúng phân công')]),
('3.4.3. Ghi và xác nhận chỉ số',[
('READ-01','Ghi chỉ số hợp lệ','Đầu 0; cuối 350; đúng kỳ và phân công','Sản lượng 350; Chờ xác nhận','Lưu chỉ số và trạng thái đúng'),
('READ-02','Chặn chỉ số giảm','Đầu 100; cuối 90','Không lưu; yêu cầu kiểm tra chỉ số','Báo cuối kỳ phải từ đầu kỳ trở lên'),
('READ-03','Trả lại chỉ số','Bản ghi chờ xác nhận; có lý do','Chuyển Trả lại; cho nhân viên ghi sửa','Lưu lý do và hiển thị Trả lại'),
('READ-04','Xác nhận, tính tiền','350 kWh; giá minh họa; VAT 8%','Đã xác nhận; tổng hóa đơn 921.348 đ','Hóa đơn có đúng chi tiết bậc và tổng tiền')]),
('3.4.4. Thanh toán và in hóa đơn',[
('PAY-01','Thu đủ một lần','Hóa đơn còn 921.348 đ; Tiền mặt','Thu 921.348 đ; số dư 0; Đã thanh toán','Giao dịch thu và trạng thái được cập nhật'),
('PAY-02','Chặn thu thiếu hoặc thừa','Gọi nghiệp vụ thu với 900.000 hoặc 950.000 đ; còn 921.348 đ','Từ chối; không tạo giao dịch thu','Báo phải thanh toán toàn bộ một lần'),
('PAY-03','Chặn thu trùng','Hóa đơn đã thanh toán đủ','Không tạo thêm giao dịch thu','Không còn thao tác Thu tiền; chặn ghi trùng'),
('PRINT-01','Xem trước, in hóa đơn','Hóa đơn đã thu; có máy in/PDF','Mở bản xem trước với nội dung đúng','Hiển thị hóa đơn và cho chọn in')])]
for title,rows in groups:
    h(title,3);table(['Mã TC','Mục tiêu','Dữ liệu đầu vào','Kết quả mong đợi','Kết quả thực tế','Trạng thái'],[list(r)+['Pass'] for r in rows],[1.4,2.1,3.1,3.35,3.85,1.5],10)
para('Ca PAY-02 kiểm tra điều kiện bảo vệ ở lớp nghiệp vụ/cơ sở dữ liệu; giao diện thu tiền chỉ cho chọn hình thức và tự lấy số tiền phải thu. Kiểm thử in cần có máy in hoặc Microsoft Print to PDF. Các ca liên quan đến cắt điện tự động do công nợ chưa được đưa vào bảng kết quả vì chức năng này chưa triển khai.')
doc.save(OUT/'Report_hoan_thien.docx')
(OUT/'Huong_dan_chup_anh.txt').write_text('ẢNH CẦN BỔ SUNG CHO MỤC 3.3\nDùng cùng một khách hàng, công tơ, hợp đồng và kỳ xuyên suốt.\n\n'+'\n\n'.join(f'{code} - {title}\n{ins}' for code,title,ins in shots),encoding='utf-8')
print('Saved',OUT/'Report_hoan_thien.docx')
print('paragraphs',len(doc.paragraphs),'tables',len(doc.tables),'inline images',len(doc.inline_shapes))
