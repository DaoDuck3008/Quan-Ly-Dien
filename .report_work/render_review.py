from pathlib import Path
import pypdfium2 as pdf
from PIL import Image,ImageDraw
root=Path(__file__).parent
d=pdf.PdfDocument(str(root/'review.pdf'))
folder=root/'render';folder.mkdir(exist_ok=True)
print('Pages:',len(d))
texts=[];thumbs=[]
for i,page in enumerate(d):
    im=page.render(scale=1.25).to_pil(); im.save(folder/f'page-{i+1}.png')
    thumb=im.copy();thumb.thumbnail((238,340));tile=Image.new('RGB',(250,365),'#dddddd');tile.paste(thumb,((250-thumb.width)//2,20));ImageDraw.Draw(tile).text((8,3),str(i+1),fill='black');thumbs.append(tile)
    texts.append(page.get_textpage().get_text_range())
for j in range(0,len(thumbs),12):
    subset=thumbs[j:j+12];sheet=Image.new('RGB',(1000,365*((len(subset)+3)//4)),'white')
    for k,t in enumerate(subset):sheet.paste(t,((k%4)*250,(k//4)*365))
    sheet.save(folder/f'contact-{j//12+1}.png')
(root/'page_text.txt').write_text('\n\n'.join(f'PAGE {i+1}\n{t}' for i,t in enumerate(texts)),encoding='utf-8')
print([(i+1,t[:70].replace('\r',' ').replace('\n',' ')) for i,t in enumerate(texts)])
