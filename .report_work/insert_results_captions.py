from pathlib import Path
import re
from docx import Document
from docx.text.paragraph import Paragraph
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm,Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH

root=Path(__file__).resolve().parent.parent
path=root/'BaoCao_hoan_thien/Report_hoan_thien.docx'
doc=Document(path)
backup=root/'.report_work/before_results.docx'
if not backup.exists():backup.write_bytes(path.read_bytes())
images=Path('D:/HocTap/TIn ứng dụng trong TCNH/BTL/ui_results')
files=sorted(images.glob('*.png'))
assert len(files)==7

def text_of(e):return ''.join(e.xpath('.//w:t/text()'))
def replace(p,new):
    if p.runs:
        p.runs[0].text=new
        for r in p.runs[1:]:r.text=''
    else:p.add_run(new)

for table in list(doc.tables):
    s=table.cell(0,0).text
    match=re.match(r'\[CHÈN ẢNH 3\.(\d):',s)
    if match:
        idx=int(match.group(1))-1
        el=OxmlElement('w:p');table._tbl.addprevious(el)
        p=Paragraph(el,doc._body);p.alignment=WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.first_line_indent=Cm(0)
        p.paragraph_format.keep_with_next=True
        p.add_run().add_picture(str(files[idx]),width=Cm(15.1))
        table._tbl.getparent().remove(table._tbl)

on=False
for p in doc.paragraphs:
    if p.text=='3.3. Kết quả đạt được':on=True
    if p.text.startswith('3.4.'):on=False
    if on:
        s=p.text.replace('34 Dịch Vọng Hậu, Cầu Giấy, Hà Nội','33 Dịch Vọng Hậu')
        s=s.replace('Hai mã hợp đồng và công tơ này tiếp nối cách đánh mã đang dùng trong hệ thống và chưa tồn tại tại thời điểm chuẩn bị kịch bản. Mã khách hàng được hệ thống tự sinh sau khi lưu hồ sơ.','Sau khi lưu, hệ thống sinh mã khách hàng PD01HM0002010. Hóa đơn phát sinh trong luồng này có mã HD-3005, được lập ngày 10/12/2026.')
        s=s.replace('Các thông tin kỳ, tuyến, phân công và biểu giá được đối chiếu với CSDL đang chạy; hồ sơ, bản ghi chỉ số, hóa đơn và khoản thu của Nguyễn Tùng Dương sẽ phát sinh khi thực hiện lần lượt các bước dưới đây.','Các thông tin hồ sơ, chỉ số, hóa đơn và bản in được thể hiện trong ảnh chụp kết quả thực hiện trên hệ thống dưới đây.')
        s=s.replace('Điện thoại, định danh và thông tin ngân hàng để trống nếu chưa cung cấp.','Nhập số điện thoại 0353102408; các thông tin định danh và ngân hàng không cung cấp được để trống.')
        s=s.replace('Nhập chỉ số cuối kỳ 350 và ghi chú “Ghi chỉ số kỳ 12/2026”, rồi chọn Lưu.','Nhập chỉ số cuối kỳ 350 rồi chọn Lưu.')
        s=s.replace('nhập cuối kỳ 350 và ghi chú “Ghi chỉ số kỳ 12/2026”, rồi chọn Lưu.','nhập cuối kỳ 350 rồi chọn Lưu.')
        s=s.replace('Mã hóa đơn được hệ thống sinh sau khi xác nhận chỉ số và được dùng thống nhất khi thanh toán, in; không nhập trước một mã hóa đơn cố định.','Hệ thống sinh hóa đơn HD-3005, lập ngày 10/12/2026; mã này được dùng thống nhất khi thanh toán và in.')
        s=s.replace('chọn hóa đơn còn phải thu 921.348 đồng','chọn hóa đơn HD-3005 còn phải thu 921.348 đồng')
        s=s.replace('Chọn hóa đơn còn phải thu 921.348 đồng','Chọn hóa đơn HD-3005 còn phải thu 921.348 đồng')
        s=s.replace('Mã khách hàng, mã hóa đơn, thời điểm lập và thời điểm thu lấy theo bản ghi được hệ thống sinh thực tế.','Bản in hiển thị mã khách hàng PD01HM0002010, mã hóa đơn HD-3005 và số hóa đơn 00003005; hình thức thanh toán là tiền mặt.')
        if s!=p.text:replace(p,s)

# SEQ với kết quả hiển thị sẵn; Word có thể cập nhật và tạo danh mục theo nhãn.
counts={}; objects=[];chapter=1;heading='';prev=''
for e in list(doc.element.body):
    txt=text_of(e)
    if txt.startswith('CHƯƠNG I.'):chapter=1
    elif txt.startswith('CHƯƠNG II.'):chapter=2
    elif txt.startswith('CHƯƠNG III.'):chapter=3
    ps=e.xpath('./w:pPr/w:pStyle/@w:val')
    if ps and 'Heading' in ps[0]:heading=txt
    figure=e.tag==qn('w:p') and bool(e.xpath('.//w:drawing | .//w:pict'))
    tab=e.tag==qn('w:tbl')
    if figure or tab:objects.append((e,'Hình' if figure else 'Bảng',chapter,heading,prev))
    if txt:prev=txt

def new_para_before(e):
    p=OxmlElement('w:p');e.addprevious(p);return Paragraph(p,doc._body)
def new_para_after(e):
    p=OxmlElement('w:p');e.addnext(p);return Paragraph(p,doc._body)
def clear_content(p):
    for child in list(p._p):
        if child.tag!=qn('w:pPr'):p._p.remove(child)
def seq(p,label,number,reset):
    # Complex field, as produced by Word Insert Caption.
    for kind,value in [('begin',None),('instr',f' SEQ {label} '+('\\r 1 ' if reset else '')+'\\* ARABIC '),('separate',None),('text',str(number)),('end',None)]:
        run=p.add_run()
        if kind in ['begin','separate','end']:
            el=OxmlElement('w:fldChar');el.set(qn('w:fldCharType'),kind)
        elif kind=='instr':
            el=OxmlElement('w:instrText');el.set(qn('xml:space'),'preserve');el.text=value
        else:run.text=value;continue
        run._r.append(el)

figure_index=0
for e,label,ch,head,prev in objects:
    key=(label,ch);counts[key]=counts.get(key,0)+1;num=counts[key]
    nextel=e.getnext()
    old=text_of(nextel) if nextel is not None and nextel.tag==qn('w:p') else ''
    existing=re.match(r'^(Hình|Bảng)\s+\d+(?:\.\d+)*[.:]?\s*(.*)$',old)
    if label=='Hình':
        figure_index+=1
        p=Paragraph(nextel,doc._body) if existing and existing.group(1)=='Hình' else new_para_after(e)
        if existing:description=existing.group(2)
        elif ch==1:description={1:'Phiếu đề nghị cấp điện',2:'Hợp đồng mua bán điện',3:'Mẫu hóa đơn tiền điện'}.get(figure_index,'Chứng từ nghiệp vụ')
        elif head.startswith('2.2.'):description='Biểu đồ use case tổng quát'
        elif head.startswith('2.3.'):description='Phân rã các use case'
        elif head.startswith('2.5.16.'):description='Biểu đồ thực thể và mối quan hệ (ERD)'
        else:
            subject=re.sub(r'^\d+(?:\.\d+)*\.\s*','',head)
            kind='Biểu đồ tuần tự' if 'tuần tự' in prev else 'Biểu đồ hoạt động'
            description=f'{kind} – {subject}'
        Paragraph(e,doc._body).paragraph_format.keep_with_next=True
    else:
        p=new_para_before(e)
        subject=re.sub(r'^\d+(?:\.\d+)*\.\s*','',head)
        if ch==1:description='Tính tiền điện theo bậc cho sản lượng 350 kWh'
        elif head.startswith('2.4.'):description='Đặc tả use case – '+subject
        elif head.startswith('2.5.'):description='Thiết kế bảng '+subject.lower()
        elif head.startswith('3.2.'):description='Cấu trúc thư mục chính của phần mềm'
        else:description='Kiểm thử – '+subject
    clear_content(p);p.style=doc.styles['Caption']
    p.alignment=WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent=Cm(0)
    p.paragraph_format.space_before=Pt(4);p.paragraph_format.space_after=Pt(6)
    p.paragraph_format.keep_with_next=label=='Bảng'
    p.paragraph_format.keep_together=True
    p.add_run(f'{label} {ch}.');seq(p,label,num,num==1);p.add_run('. '+description)
    for r in p.runs:r.font.name='Times New Roman';r.font.size=Pt(13 if ch==3 else 12);r.italic=True;r.bold=False

in3=False
for e in doc.element.body:
    txt=text_of(e)
    if txt.startswith('CHƯƠNG III.'):in3=True
    if in3:
        for r in e.xpath('.//w:r'):
            pr=r.find(qn('w:rPr'))
            if pr is None:pr=OxmlElement('w:rPr');r.insert(0,pr)
            for tag in ['sz','szCs']:
                v=pr.find(qn('w:'+tag))
                if v is None:v=OxmlElement('w:'+tag);pr.append(v)
                v.set(qn('w:val'),'26')
        if e.tag==qn('w:p'):
            p=Paragraph(e,doc._body)
            if p.style.name.startswith('Heading') or p.style.name=='Caption' or e.xpath('.//w:drawing'):p.paragraph_format.first_line_indent=Cm(0)
            elif p.text.strip():p.paragraph_format.first_line_indent=Cm(1.27);p.paragraph_format.widow_control=True

settings=doc.settings.element
up=settings.find(qn('w:updateFields'))
if up is None:up=OxmlElement('w:updateFields');settings.append(up)
up.set(qn('w:val'),'true')
doc.save(path)
print('Captions:',counts,'total',len(objects));print('Inserted',len(files),'screenshots')
assert not any('[CHÈN ẢNH' in c.text for t in doc.tables for r in t.rows for c in r.cells)
