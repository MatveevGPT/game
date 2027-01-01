"""Typeset the physical objects. Each record includes its real printed size in cm."""
from pathlib import Path
from PIL import Image,ImageFont,ImageDraw
import numpy as np
import wave
root=Path(__file__).resolve().parents[1]
src=root.parent/'Assets/Game/Darkroom/Resources/Night'
out=root/'Intermediate/Print'
out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(1979)
fonts=Path('C:/Windows/Fonts')
def type_line(draw,word,face,rect,fill):
    x,y,w,h=rect
    for size in range(int(h*1.35),5,-2):
        f=ImageFont.truetype(str(fonts/(face+'.ttf')),size)
        a,b,c,d=draw.textbbox((0,0),word,font=f)
        if c-a<=w and d-b<=h: break
    draw.text((x+(w-a-c)/2,y+(h-b-d)/2),word,font=f,fill=fill)
def weather(im):
    a=np.asarray(im).astype(np.float32)
    h,w=a.shape[:2]
    y,x=np.indices((h,w))
    edge=np.minimum.reduce([x,y,w-1-x,h-1-y])
    grain=rng.normal(0,7,(h,w))+rng.normal(0,4,(h,1))
    for k in (3,17,45):
        grain+=rng.normal(0,3,(1+h//k,1+w//k))[y//k,x//k]
    chip=(edge<rng.exponential(3,(h,w)))|(grain>27)
    a+=grain[:,:,None]
    a[chip]=a[chip]*.44+[71,56,39]
    return Image.fromarray(a.clip(0,255).astype('uint8'))
ivory='#eddfb6'
brass='#bd985e'
ink='#37291f'
# Dimensions, pixel size, ground, ink and typeface.
plates={'Проявочная':(151,24,1500,240,'#541f19',ivory,'bahnschrift'),
        'Открыто':(73,24,900,296,'#214741',ivory,'georgiab'),
        'Закрыто':(73,24,900,296,'#682c23',ivory,'georgiab'),
        'Выдача':(52,11,728,154,'#213737',brass,'timesbd'),
        'Свет':(4.5,1,234,52,'#d7cdb5','#594b37','bahnschrift'),
        'ФП–04':(34,7,450,96,'#282220',ivory,'bahnschrift'),
        '0 4':(39,24,506,310,'#401f18',brass,'timesbd'),
        'Невостребованные, 1994':(117,11,1090,104,'#beac88',ink,'consolab'),
        'Д–76':(8,3.8,218,100,'#e3ce9c',ink,'consolab')}
for i in range(3):plates['Октябрь 198'+str(i+4)]=(22,3.4,370,56,'#281e19','#d3ac74','times')
for i in range(1,6):plates['№ 0'+str(i)]=(23,10,256,108,'#d3bf9c',ink,'consolab')
for i in range(101,126):plates[f'№ {i}']=(12.5,4.4,232,82,'#d9c7a6',ink,'consolab')
for i in range(110,128):plates[str(i)]=(17,6.6,196,76,'#e3d4b8',ink,'consolab')
sheet=Image.new('RGB',(4096,2048),'#67523a')
table=[]
x=y=16;row=0
for word,(cw,ch,w,h,bg,fg,face) in sorted(plates.items(),key=lambda z:-z[1][3]):
    if x+w+16>4096:x=16;y+=row+24;row=0
    assert y+h+16<2048
    im=Image.new('RGB',(w,h),bg);d=ImageDraw.Draw(im)
    big=word in ['Проявочная','Выдача','Открыто','Закрыто','0 4']
    if big:
        for i in [8,14]:d.rounded_rectangle((i,i,w-1-i,h-1-i),radius=8,outline=brass,width=3 if i==8 else 1)
        for cx in (27,w-28):
            d.ellipse((cx-6,h/2-6,cx+6,h/2+6),fill=brass,outline=ink)
            d.line((cx-4,h/2+3,cx+4,h/2-3),fill=ink,width=2)
    if word in ['Открыто','Закрыто']:
        type_line(d,'Ф О Т О А Т Е Л Ь Е     •     0 4','arialbd',(0,37,w,29),brass)
        type_line(d,word.upper(),face,(55,80,w-110,113),fg)
        type_line(d,'ЧАСЫ РАБОТЫ     9 — 19     /     ВЫХОДНОЙ   ВС','arialbd',(0,218,w,27),ivory)
    else:
        text=' '.join(word.upper()) if word in ['Проявочная','Выдача','Свет'] else word
        type_line(d,text,face,(w*.08,h*.19,w*.84,h*.62),fg)
    sheet.paste(weather(im),(x,y))
    table.append(f'{word}|{x}|{y}|{w}|{h}|{cw}|{ch}')
    x+=w+24;row=max(h,row)
sheet.save(out/'Plates.png')
(root/'Content/Salon/Plates.txt').write_text('\n'.join(table),encoding='utf-8-sig')
titles=['Оптика','Свет и тень','ЗЕНИТ','Фотографика','Москва','Негатив','Практикум','КИНО','Портрет','ОПТИКА','Объектив','Сибирь','ЭКРАН','Смена','Архив','Детство']
colors=['#35413a','#852d21','#ad935c','#2d3634','#704139','#ccbc92','#45312a','#394752']
books=Image.new('RGB',(2048,1024))
for j,word in enumerate(titles):
    im=Image.new('RGB',(960,116),colors[j%8]);d=ImageDraw.Draw(im)
    fg=ink if j%8 in (2,5) else ivory
    for i in (27,37,858,925):d.line((i,3,i,113),fg,3)
    d.rectangle((92,0,124,116),fill=brass)
    type_line(d,word,['timesbd','arialbd','georgia','bahnschrift'][j%4],(153,17,658,82),fg)
    type_line(d,str(74+j),'consolab',(862,26,60,65),fg)
    books.paste(weather(im).transpose(Image.Transpose.ROTATE_270),(128*j+6,32))
books.save(out/'Bindings.png')
# Crossfade the room noise and rain into sample-continuous loops. Steps are mono for positioning.
for key in ['Hum','Rain','Steps','Motor','Click','Foley']:
    with wave.open(str(root/'Tools/Art/Hum.wav' if key=='Hum' else src/(key.lower()+'.wav'))) as f:
        rate=f.getframerate()
        a=np.frombuffer(f.readframes(f.getnframes()),'<i2').reshape(-1,f.getnchannels()).astype(float)
    if key in ['Hum','Rain']:
        n=rate
        t=np.linspace(0,np.pi/2,n)[:,None]
        a[-n:]=a[-n:]*np.cos(t)+a[:n]*np.sin(t)
        a=a[n:]
        if key=='Hum':a*=9
    else:a=a.mean(1,keepdims=True)
    with wave.open(str(out/(key+'.wav')),'wb') as f:
        f.setparams((a.shape[1],2,rate,0,'NONE',''))
        f.writeframes(a.clip(-32767,32767).astype('<i2').tobytes())
