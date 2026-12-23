from pathlib import Path
from docx import Document
from docx.shared import Cm,Pt,RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
root=Path(__file__).resolve().parent.parent
source=root/'BaoCao_hoan_thien/Report_co_anh_caption.docx'
doc=Document(source)
(root/'.report_work/before_assignments.docx').write_bytes(source.read_bytes())
heading=next(p for p in doc.paragraphs if p.text=='BẢNG THÀNH VIÊN NHÓM VÀ PHÂN CÔNG CÔNG VIỆC')
heading.paragraph_format.keep_with_next=True

# Native bullet list shared by the task cells.
numbering=doc.part.numbering_part.element
aids=[int(x.get(qn('w:abstractNumId'))) for x in numbering.findall(qn('w:abstractNum'))]
nids=[int(x.get(qn('w:numId'))) for x in numbering.findall(qn('w:num'))]
aid=max(aids+[0])+1;nid=max(nids+[0])+1
abstract=OxmlElement('w:abstractNum');abstract.set(qn('w:abstractNumId'),str(aid))
level=OxmlElement('w:lvl');level.set(qn('w:ilvl'),'0')
for tag,val in [('start','1'),('numFmt','bullet'),('lvlText','•'),('lvlJc','left')]:
    el=OxmlElement('w:'+tag);el.set(qn('w:val'),val);level.append(el)
pr=OxmlElement('w:pPr');ind=OxmlElement('w:ind');ind.set(qn('w:left'),'180');ind.set(qn('w:hanging'),'180');pr.append(ind);level.append(pr)
abstract.append(level);numbering.append(abstract)
num=OxmlElement('w:num');num.set(qn('w:numId'),str(nid));link=OxmlElement('w:abstractNumId');link.set(qn('w:val'),str(aid));num.append(link);numbering.append(num)

members=[
('1','Đào Anh Đức\n(Nhóm trưởng)','2354800008',['Điều phối, tổng hợp báo cáo.','Mô tả bài toán, yêu cầu hệ thống.','Xây dựng UC tổng quát, phân rã UC.','Lập trình chính, tích hợp phần mềm.']),
('2','Lương Thế Cường','2354800…',['Thiết kế CSDL, biểu đồ ERD.','Xây dựng script SQL.','Lập trình chính, kiểm tra tính tiền điện.']),
('3','Phạm Ngọc Hải','2354800210',['Phân tích UC ghi và xác nhận chỉ số.','Vẽ sequence, activity cho 4 UC: tạo biểu giá, tạo kỳ ghi, ghi và xác nhận chỉ số.','Thiết kế giao diện đăng nhập, hồ sơ, chỉ số.']),
('4','Nguyễn Tùng Dương','2354800239',['Phân tích UC thanh toán, yêu cầu và duyệt điều chỉnh.','Vẽ sequence, activity tương ứng.','Thiết kế giao diện kỳ ghi, hóa đơn, thanh toán.','Chạy thử, chụp ảnh kết quả.']),
('5','Bùi Nguyễn Minh Hiếu','2354800…',['Phân tích UC tạo biểu giá điện.','Phân tích UC tạo kỳ ghi điện.'])]
t=doc.add_table(rows=1,cols=4);t.autofit=False
widths=[.8,3.2,2.7,8.8]
for c,s in zip(t.rows[0].cells,['STT','Họ tên','MSV','Công việc']):c.text=s
for idx,name,msv,tasks in members:
    cells=t.add_row().cells
    for c,s in zip(cells[:3],[idx,name,msv]):c.text=s
    for i,task in enumerate(tasks):
        p=cells[3].paragraphs[0] if i==0 else cells[3].add_paragraph()
        p.add_run(task)
        props=p._p.get_or_add_pPr();np=OxmlElement('w:numPr');il=OxmlElement('w:ilvl');il.set(qn('w:val'),'0');ni=OxmlElement('w:numId');ni.set(qn('w:val'),str(nid));np.extend([il,ni]);props.append(np)
for i,row in enumerate(t.rows):
    row._tr.get_or_add_trPr().append(OxmlElement('w:cantSplit'))
    if i==0:row._tr.get_or_add_trPr().append(OxmlElement('w:tblHeader'))
    for j,c in enumerate(row.cells):
        c.width=Cm(widths[j]);tcpr=c._tc.get_or_add_tcPr()
        borders=OxmlElement('w:tcBorders')
        for edge in ['top','left','bottom','right']:
            el=OxmlElement('w:'+edge);el.set(qn('w:val'),'single');el.set(qn('w:sz'),'6');el.set(qn('w:color'),'333333');borders.append(el)
        tcpr.append(borders)
        if i==0:
            sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'92D050');tcpr.append(sh)
        for p in c.paragraphs:
            p.paragraph_format.first_line_indent=Cm(0) if j<3 or i==0 else Cm(-.32)
            p.paragraph_format.left_indent=Cm(.32) if j==3 and i else Cm(0)
            p.paragraph_format.space_before=Pt(3);p.paragraph_format.space_after=Pt(3);p.paragraph_format.line_spacing=1.05
            p.alignment=WD_ALIGN_PARAGRAPH.LEFT
            for r in p.runs:r.font.name='Times New Roman';r.font.size=Pt(12);r.bold=i==0

cap=doc.add_paragraph(style='Caption');cap.alignment=WD_ALIGN_PARAGRAPH.CENTER;cap.paragraph_format.first_line_indent=Cm(0);cap.paragraph_format.keep_with_next=True
cap.add_run('Bảng ')
for kind,value in [('begin',None),('instr',' SEQ Bảng \\r 1 \\* ARABIC '),('separate',None),('text','1'),('end',None)]:
    r=cap.add_run()
    if kind=='text':r.text=value;continue
    el=OxmlElement('w:instrText' if kind=='instr' else 'w:fldChar')
    if kind=='instr':el.set(qn('xml:space'),'preserve');el.text=value
    else:el.set(qn('w:fldCharType'),kind)
    r._r.append(el)
cap.add_run('. Phân công công việc của các thành viên')
for r in cap.runs:r.font.name='Times New Roman';r.font.size=Pt(12);r.font.color.rgb=RGBColor(0,0,0);r.italic=True
heading._p.addnext(cap._p);cap._p.addnext(t._tbl)
note=doc.add_paragraph('MSV của Lương Thế Cường và Bùi Nguyễn Minh Hiếu cần bổ sung các chữ số còn thiếu.');note.paragraph_format.first_line_indent=Cm(0)
for r in note.runs:r.font.name='Times New Roman';r.font.size=Pt(11);r.italic=True
t._tbl.addnext(note._p)
try:doc.save(source);out=source
except PermissionError:
    out=source.with_name('Report_hoan_chinh.docx');doc.save(out)
(root/'.report_work/print_review.docx').write_bytes(out.read_bytes())
print('Saved',out)
