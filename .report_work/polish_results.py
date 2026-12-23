from pathlib import Path
from docx import Document
from docx.shared import RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
path=Path('BaoCao_hoan_thien/Report_co_anh_caption.docx')
d=Document(path)
for p in d.paragraphs:
    if p.style.name=='Caption':
        for r in p.runs:r.font.color.rgb=RGBColor(0,0,0)
    if p._p.xpath('.//w:drawing | .//w:pict'):
        breaks=p._p.xpath('.//w:br[@w:type="page"]')
        if breaks:
            cap=p._p.getnext()
            for br in breaks:br.getparent().remove(br)
            after=OxmlElement('w:p');r=OxmlElement('w:r');br=OxmlElement('w:br');br.set(qn('w:type'),'page');r.append(br);after.append(r);cap.addnext(after)
for table in d.tables:
    if table.rows[0].cells[0].text=='Mã TC':
        for ri,row in enumerate(table.rows):
            for cell in row.cells:
                for p in cell.paragraphs:
                    p.paragraph_format.keep_with_next=ri<len(table.rows)-1
                    p.paragraph_format.keep_together=True
d.save(path)
Path('.report_work/print_review.docx').write_bytes(path.read_bytes())
print('Polished captions, image page breaks and test table flow.')
