from docx import Document
from docx.oxml.ns import qn
d=Document('BaoCao_hoan_thien/Report_hoan_thien.docx')
chapter='';heading='';prev=''
for i,e in enumerate(d.element.body):
    t=''.join(e.xpath('.//w:t/text()'))
    if t.startswith('CHƯƠNG'):chapter=t
    if e.tag==qn('w:p'):
        ps=e.xpath('./w:pPr/w:pStyle/@w:val')
        if ps and 'Heading' in ps[0]:heading=t
    if e.tag==qn('w:tbl') or e.xpath('.//w:drawing | .//w:pict'):
        print(i,e.tag.split('}')[-1],heading,'PREV:',prev[:85],'TEXT:',t[:85])
    if t:prev=t
print('indents',[(p.text[:70],p.paragraph_format.first_line_indent.cm if p.paragraph_format.first_line_indent else None) for p in d.paragraphs if p.text.startswith(('Phần mềm','SQL Server','Luồng thực'))])
