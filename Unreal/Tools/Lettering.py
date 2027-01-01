"""Build the PT Serif print mask and its UV table from the exported strings."""
from pathlib import Path
from struct import unpack
from PIL import Image, ImageFont, ImageDraw

root = Path(__file__).resolve().parents[1]
src = root.parent / 'Assets/Game/Darkroom/Resources/Night'
dest = root / 'Content/Salon'
with (dest/'Salon.bin').open('rb') as f:
    def integer():
        return unpack('<i', f.read(4))[0]
    assert integer() == 507
    f.read(72)
    words = {'Закрыто'}
    while (record := integer()) in (1, 2):
        f.read(28)
        if record == 2:
            words.add(f.read(integer()).decode('utf8'))

font = ImageFont.truetype(str(src/'PTSerif.ttf'), 112)
page = Image.new('RGB', (2048,2048))
pen = ImageDraw.Draw(page)
x = y = 16
table = []
for word in sorted(words, key=lambda s: (-len(s),s)):
    left, top, right, bottom = pen.textbbox((0,0),word,font=font,stroke_width=2)
    w,h = right-left,bottom-top
    if x+w+16>2048:
        x=16
        y+=168
    assert y+h+16<=2048 and h<140
    pen.text((x-left,y-top),word,font=font,fill='white',stroke_width=2)
    table.append(f'{word}|{x-6}|{y-6}|{w+12}|{h+12}')
    x+=w+32
out=root/'Intermediate/Print'
out.mkdir(parents=True,exist_ok=True)
page.save(out/'PTSerifMask.png')
(dest/'Lettering.txt').write_text('\n'.join(table),encoding='utf-8-sig')
print(len(table),'distinct labels')

