from pathlib import Path
from copy import deepcopy
from docx import Document
from docx.text.paragraph import Paragraph
from docx.shared import Pt
from docx.oxml import OxmlElement

root=Path(__file__).resolve().parent.parent
path=root/'BaoCao_hoan_thien/Report_hoan_thien.docx'
doc=Document(path)
def set_text(p,text):
    if p.runs:
        p.runs[0].text=text
        for r in p.runs[1:]:r.text=''
    else:p.add_run(text)

names={'NGUOI_DUNG':'Người dùng','KHACH_HANG':'Khách hàng','TUYEN_GHI_DIEN':'Tuyến ghi điện','KY_GHI_DIEN':'Kỳ ghi điện','PHIEN_BAN_GIA':'Phiên bản giá','DIEM_SU_DUNG':'Điểm sử dụng','HOP_DONG':'Hợp đồng','CONG_TO':'Công tơ','PHAN_CONG_TUYEN':'Phân công tuyến','CHI_SO_CONG_TO':'Chỉ số công tơ','MUC_GIA':'Mức giá','HOA_DON':'Hóa đơn','CHI_TIET_HOA_DON':'Chi tiết hóa đơn','GIAO_DICH_THU':'Giao dịch thu','YEU_CAU_DIEU_CHINH':'Yêu cầu điều chỉnh'}
for p in list(doc.paragraphs):
    if p.text.startswith('2.5.') and '. Bảng ' in p.text:
        prefix,raw=p.text.split('. Bảng ',1)
        if raw in names:
            set_text(p,prefix+'. '+names[raw])
            new=deepcopy(p._p)
            p._p.addnext(new)
            q=Paragraph(new,p._parent);q.style=doc.styles['Normal']
            set_text(q,'Tên bảng lưu trong CSDL: '+raw+'.')
            q.paragraph_format.keep_with_next=True
            q.paragraph_format.space_before=Pt(0)
            q.paragraph_format.space_after=Pt(4)
            for r in q.runs:r.bold=False;r.italic=True;r.font.name='Times New Roman';r.font.size=Pt(11);r.font.color.rgb=None

rewrite={
'Luồng minh họa theo dõi': 'Luồng thực hiện được trình bày cho hồ sơ khách hàng Nguyễn Tùng Dương trong kỳ 12/2026, từ tạo hồ sơ đến thu tiền và in hóa đơn. Hệ thống đã có kỳ ghi từ ngày 01/12/2026 đến 31/12/2026; tuyến CG-T02 · Dịch Vọng Hậu · Cầu Giấy đã được phân công cho tài khoản ghidien. Hồ sơ Nguyễn Tùng Dương được tạo mới ở bước đầu, sử dụng hợp đồng CG26-HD-126, công tơ CG26-CT-126, địa chỉ nhập khi tạo là 34 Dịch Vọng Hậu, Cầu Giấy, Hà Nội; ngày hiệu lực và lắp đặt 10/12/2026, chỉ số ban đầu 0 kWh. Hai mã hợp đồng và công tơ này tiếp nối cách đánh mã đang dùng trong hệ thống và chưa tồn tại tại thời điểm chuẩn bị kịch bản. Mã khách hàng được hệ thống tự sinh sau khi lưu hồ sơ.',
'Biểu giá minh họa dùng': 'Biểu giá sử dụng là “Sinh hoạt từ 01/11/2026 · QĐ 2892/QĐ-BCT”, phiên bản mới nhất đang lưu trong CSDL, có hiệu lực từ 01/11/2026 và chưa có ngày kết thúc. Biểu giá gồm năm bậc với các ngưỡng 100, 200, 400, 700 kWh; đơn giá lần lượt 1.901, 2.289, 2.894, 3.456 và 3.844 đồng/kWh; thuế suất 8%. Chỉ số cuối kỳ nhập là 350 kWh, tương ứng sản lượng 350 kWh. Các thông tin kỳ, tuyến, phân công và biểu giá được đối chiếu với CSDL đang chạy; hồ sơ, bản ghi chỉ số, hóa đơn và khoản thu của Nguyễn Tùng Dương sẽ phát sinh khi thực hiện lần lượt các bước dưới đây.',
'Nhân viên nghiệp vụ đăng nhập bằng tài khoản nghiepvu': 'Nhân viên nghiệp vụ đăng nhập bằng tài khoản nghiepvu, mở Hồ sơ và chọn Tạo hồ sơ. Nhập họ tên Nguyễn Tùng Dương, địa chỉ 34 Dịch Vọng Hậu, Cầu Giấy, Hà Nội; chọn tuyến CG-T02 · Dịch Vọng Hậu · Cầu Giấy. Nhập mã hợp đồng CG26-HD-126, nhóm giá Sinh hoạt, serial công tơ CG26-CT-126, chỉ số ban đầu 0 kWh và ngày hiệu lực, lắp đặt 10/12/2026. Điện thoại, định danh và thông tin ngân hàng để trống nếu chưa cung cấp. Chọn Lưu, sau đó chọn hồ sơ vừa tạo để kiểm tra mã khách hàng tự sinh và liên kết giữa khách hàng, điểm sử dụng, hợp đồng và công tơ.',
'Quản lý đăng nhập bằng quanly': 'Quản lý đăng nhập bằng quanly, mở Biểu giá và chọn “Sinh hoạt từ 01/11/2026 · QĐ 2892/QĐ-BCT” để đối chiếu năm đơn giá và thuế suất 8%. Tại Kỳ ghi điện, chọn kỳ 12/2026 đã có, kiểm tra ngày bắt đầu 01/12/2026 và ngày kết thúc 31/12/2026. Trong chi tiết phân công, tuyến CG-T02 · Dịch Vọng Hậu · Cầu Giấy đã được giao cho ghidien; giữ nguyên phân công này, không tạo lại kỳ hoặc giao trùng tuyến. Công tơ CG26-CT-126 thuộc hồ sơ mới sẽ được hiển thị cho nhân viên phụ trách tuyến khi tra cứu danh sách chỉ số.',
'Nhân viên ghidien đăng nhập': 'Nhân viên ghidien đăng nhập, mở Chỉ số, lọc kỳ 12/2026, tuyến CG-T02 · Dịch Vọng Hậu · Cầu Giấy và trạng thái Chưa ghi. Tìm công tơ CG26-CT-126 của Nguyễn Tùng Dương, chọn Nhập chỉ số, nhập cuối kỳ 350 và ghi chú “Ghi chỉ số kỳ 12/2026”, rồi chọn Lưu. Với chỉ số đầu kỳ 0, hệ thống tính sản lượng 350 kWh và chuyển bản ghi sang Chờ xác nhận. Ngày ghi được hệ thống ghi nhận khi lưu và phải nằm trong khoảng ghi điện của kỳ. Hóa đơn chưa được tạo ở bước này.',
'Nhân viên nghiệp vụ đăng nhập lại': 'Nhân viên nghiệp vụ đăng nhập lại bằng nghiepvu, mở Chỉ số, lọc kỳ 12/2026 và trạng thái Chờ xác nhận. Chọn Nguyễn Tùng Dương, công tơ CG26-CT-126, đối chiếu đầu kỳ 0, cuối kỳ 350 và sản lượng 350 kWh. Bấm Xác nhận và chấp nhận thông báo lập hóa đơn. Hệ thống áp dụng phiên bản giá có hiệu lực cho kỳ, lập hóa đơn và chuyển chỉ số sang Đã xác nhận; bản ghi không còn được sửa trực tiếp. Nếu phát hiện số liệu sai trước khi xác nhận, nhân viên chọn Trả lại và ghi rõ lý do.',
'Mở Hóa đơn, lọc kỳ': 'Mở Hóa đơn, lọc kỳ 12/2026 và tìm Nguyễn Tùng Dương hoặc hợp đồng CG26-HD-126. Chọn hóa đơn vừa lập để kiểm tra biểu giá “Sinh hoạt từ 01/11/2026 · QĐ 2892/QĐ-BCT” và các dòng tính: 100 kWh × 1.901 đồng = 190.100 đồng; 100 kWh × 2.289 đồng = 228.900 đồng; 150 kWh × 2.894 đồng = 434.100 đồng. Tiền trước thuế là 853.100 đồng, thuế 8% là 68.248 đồng và tổng tiền 921.348 đồng. Hóa đơn hiển thị Chưa thanh toán, còn phải thu 921.348 đồng. Mã hóa đơn được hệ thống sinh sau khi xác nhận chỉ số và được dùng thống nhất khi thanh toán, in; không nhập trước một mã hóa đơn cố định.',
'Thu ngân đăng nhập bằng thungan': 'Thu ngân đăng nhập bằng thungan, mở Hóa đơn, lọc kỳ 12/2026 và tìm hợp đồng CG26-HD-126 của Nguyễn Tùng Dương. Chọn hóa đơn còn phải thu 921.348 đồng, bấm Thu tiền, chọn Tiền mặt rồi chọn Lưu. Hệ thống thu toàn bộ 921.348 đồng trong một lần, không cho ghi nhận khoản nộp thiếu. Khi thành công, trạng thái chuyển thành Đã thanh toán, còn phải thu 0 đồng và xuất hiện giao dịch thu với hình thức Tiền mặt, ngày thu do hệ thống ghi nhận. Chọn đồng ý khi hệ thống hỏi in hóa đơn cho khách hàng.',
'Sau khi thu tiền, chọn đồng ý': 'Sau khi thu tiền, chọn đồng ý in trên thông báo hoặc chọn lại hóa đơn của Nguyễn Tùng Dương và bấm In hóa đơn. Tại bản xem trước, kiểm tra họ tên, địa chỉ 34 Dịch Vọng Hậu, Cầu Giấy, Hà Nội, hợp đồng CG26-HD-126, công tơ CG26-CT-126, kỳ 12/2026, sản lượng 350 kWh, tổng tiền 921.348 đồng và thông tin đã thanh toán. Mã khách hàng, mã hóa đơn, thời điểm lập và thời điểm thu lấy theo bản ghi được hệ thống sinh thực tế. Chọn máy in hoặc Microsoft Print to PDF để xuất hóa đơn. Hồ sơ, chỉ số đã xác nhận, hóa đơn và giao dịch thu được giữ lại để tra cứu.'}
inside=False
for p in doc.paragraphs:
    if p.text=='3.3. Kết quả đạt được':inside=True
    if p.text.startswith('3.4.'):inside=False
    if inside:
        if 'demo ở trên' in p.text:set_text(p,p.text.replace('demo ở trên','trình bày ở trên'))
        for prefix,new in rewrite.items():
            if p.text.startswith(prefix):set_text(p,new);break
        if p.text=='3.3.2. Chuẩn bị kỳ ghi điện và phân công tuyến':set_text(p,'3.3.2. Kiểm tra biểu giá, kỳ ghi điện và phân công tuyến')

for t in doc.tables:
    if len(t.rows)==1 and t.cell(0,0).text.startswith('[CHÈN ẢNH'):
        t.rows[0]._tr.get_or_add_trPr().append(OxmlElement('w:cantSplit'))
        for p in t.cell(0,0).paragraphs:
            s=p.text.replace('Nguyễn Minh An','Nguyễn Tùng Dương').replace('kỳ dùng demo','kỳ 12/2026').replace('CT-DEMO-001','CG26-CT-126').replace('HD-DEMO-001','CG26-HD-126')
            if '[CHÈN ẢNH 3.1:' in s:s=s.split('\n')[0]+'\nChụp biểu mẫu đã điền Nguyễn Tùng Dương, CG26-HD-126, CG26-CT-126, tuyến CG-T02, đầu kỳ 0 và ngày 10/12/2026 trước khi Lưu. Sau khi lưu có thể chụp thêm hồ sơ với mã khách hàng được sinh thực tế.'
            if '[CHÈN ẢNH 3.2:' in s:s=s.split('\n')[0]+'\nChụp kỳ 12/2026, khoảng ngày 01–31/12/2026 và phân công tuyến CG-T02 cho ghidien. Chụp thêm biểu giá “Sinh hoạt từ 01/11/2026 · QĐ 2892/QĐ-BCT” với năm đơn giá và VAT 8%.'
            set_text(p,s)
            p.alignment=0

for p in doc.paragraphs:
    if p.text=='3.4.4. Thanh toán và in hóa đơn':p.paragraph_format.page_break_before=True
    if p.text.startswith('Các bảng dưới đây trình bày ca kiểm thử'):p.paragraph_format.keep_together=True

doc.save(path)
guide=root/'BaoCao_hoan_thien/Huong_dan_chup_anh.txt'
guide.write_text('ẢNH CẦN BỔ SUNG CHO MỤC 3.3\n\nHồ sơ sẽ tạo: Nguyễn Tùng Dương; địa chỉ 34 Dịch Vọng Hậu, Cầu Giấy, Hà Nội; hợp đồng CG26-HD-126; công tơ CG26-CT-126; tuyến CG-T02 · Dịch Vọng Hậu · Cầu Giấy; đầu kỳ 0; hiệu lực và lắp đặt 10/12/2026. Mã khách hàng và hóa đơn để hệ thống tự sinh.\nKỳ 12/2026, thời gian ghi 01–31/12/2026 và phân công ghidien đã có trong DB, không tạo lại. Biểu giá mới nhất trong DB: Sinh hoạt từ 01/11/2026 · QĐ 2892/QĐ-BCT; thuế 8%. Cuối kỳ nhập 350; tổng 921.348 đồng.\n\n'+'\n\n'.join(t.cell(0,0).text for t in doc.tables if len(t.rows)==1 and t.cell(0,0).text.startswith('[CHÈN ẢNH')),encoding='utf-8')
assert sum('Tên bảng lưu trong CSDL:' in p.text for p in doc.paragraphs)==15
texts=[p.text for p in doc.paragraphs]
section='\n'.join(texts[texts.index('3.3. Kết quả đạt được'):texts.index('3.4. Kiểm thử các chức năng chính')])
assert 'demo' not in section.lower() and 'Nguyễn Minh An' not in section
assert all(x in section for x in ['CG26-HD-126','CG26-CT-126','Nguyễn Tùng Dương','CG-T02','921.348'])
print('Updated report; 15 headings renamed; instructions updated.')
