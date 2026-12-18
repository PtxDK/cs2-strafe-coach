"""Generate a rolling Panorama plot. One sample every two server ticks."""
from pathlib import Path
from math import hypot, degrees, atan2
out = Path("hud")
out.mkdir(exist_ok=True)
xml = """<root>
<styles><include src="s2r://panorama/styles/custom_game/strafe_coach.vcss_c" /></styles>
<Panel class="Root" hittest="false">
<Panel id="coach">
<Label id="speed" text="{s:text}" />
<Label id="shot" text="{s:text}" />
<Panel class="plot">
<Panel class="band" /><Panel class="rule" />
<Panel id="strip">
"""
# Two copies share one set of classes. Wrapping the strip swaps identical pixels.
for i in range(48):
    xml += f'<Panel class="sample" id="s{i}">'
    for x in (i, i+48):
        xml += f'<Panel class="cell x{x}"><Panel class="line" /><Panel class="dot" /></Panel>'
    xml += '</Panel>\n'
xml += """</Panel></Panel>
<Label class="limit" text="34%" />
</Panel>"""
for i in range(6):
    side = "left" if i % 2 == 0 else "right"
    row = ("topCard", "middleCard", "lowerCard")[i // 2]
    xml += f'<Panel id="best{i}" class="card {side} {row}"><Label class="rank" text="BEST  0{i+1}" />'
    xml += f'<Label id="stat{i}" class="stat" text="{{s:text}}" />'
    xml += '<Panel class="spark"><Panel class="band" /><Panel class="rule" />'
    for j in range(22):
        xml += f'<Panel id="m{i}_{j}" class="cell x{j}"><Panel class="line" /><Panel class="dot" /></Panel>'
    xml += f'</Panel><Label id="detail{i}" class="detail" text="{{s:text}}" /></Panel>\n'
xml += "</Panel></root>"
(out/'strafe_coach.xml').write_text(xml)
css = """
.Root {width:100%;height:100%;}
.card {width:254px; height:130px; vertical-align:center; opacity:0;
 background-color:#06131feb; border-radius:9px; border:1px solid #88ddff35;}
.card.show {opacity:1;}
.left {horizontal-align:left; margin-left:26px;}
.right {horizontal-align:right; margin-right:26px;}
.topCard {transform:translateY(-225px);}
.middleCard {transform:translateY(-85px);}
.lowerCard {transform:translateY(55px);}
.rank {margin-left:14px; margin-top:6px; color:#81e7ff; font-size:16px;}
.stat {horizontal-align:right; margin-right:14px; margin-top:4px; color:#ffffff; font-size:20px;}
.spark {margin-left:14px; margin-top:10px; width:226px; height:110px; transform:scale3d(1,0.65,1); overflow:clip;}
.detail {margin-left:14px; margin-top:104px; color:#c3d5e0; font-size:16px;}
#coach {vertical-align:bottom; horizontal-align:center; margin-bottom:116px;
 width:520px; height:148px; background-color:#08131cbb; border-radius:8px;}
#coach.off {opacity:0;}
Label {font-family:Stratum2; font-size:18px; font-weight:bold; color:#e7f2ff;}
#speed {margin-left:14px; margin-top:6px; color:#68ebff;}
#shot {horizontal-align:right; margin-right:12px; margin-top:6px;}
.limit {margin-top:89px; margin-left:8px; color:#7fffc1; font-size:16px;}
.plot {margin-left:52px; margin-top:32px; width:452px; height:110px; overflow:clip;}
.band {width:100%; height:5px; margin-top:71px; background-color:#46e69b45;}
.rule {width:100%; height:1px; margin-top:71px; background-color:#71efaedd;}
.sample {width:980px;height:110px;}
#strip {width:980px;height:110px;}
.cell {width:120px;height:110px;}
.line {width:12px; height:5px; opacity:0; border-radius:2.5px; transform-origin:0% 50%;}
.dot {opacity:0; width:9px; height:9px; margin-left:6px; border-radius:50%;}
.hit .dot {opacity:1; background-color:#ffffff;}
.miss .dot {opacity:1; background-color:#ff5969;}
"""
# Feather both edges of each stroke in its own coordinate system before rotation.
for selector, rgb in [('.line', '79e5ff'), ('.good .line', '72ffb5'), ('.air .line', 'ffb57e')]:
    css += (f'{selector} {{background-color:gradient(linear, 0% 0%, 0% 100%, '
            f'from(#{rgb}00), color-stop(0.16, #{rgb}47), color-stop(0.34, #{rgb}ff), '
            f'color-stop(0.66, #{rgb}ff), color-stop(0.84, #{rgb}47), to(#{rgb}00));}}\n')
for x in range(96):
    css += f'.x{x} {{margin-left:{10*x}px;}}\n'
for i in range(48):
    # The wrap must be instantaneous. Other steps interpolate for one sample.
    motion = 'transition-property:transform;transition-duration:0.03125s;transition-timing-function:linear;' if i else ''
    css += f'#strip.p{i} {{transform:translate3d({-38-10*i}px,0px,0px);{motion}}}\n'
for y in range(51):
    css += f'.y{y} .line {{opacity:1;margin-top:{103-y*2}px;}}\n'
    css += f'.e{y} .dot {{margin-top:{101-y*2}px;}}\n'
for d in range(-50,51):
    css += f'.d{50+d} .line {{width:{hypot(10,2*d)+2.1:.2f}px;transform:rotateZ({degrees(atan2(-2*d,10)):.2f}deg);}}\n'
(out/'strafe_coach.css').write_text(css)
