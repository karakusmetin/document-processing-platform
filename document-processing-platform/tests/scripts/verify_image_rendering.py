import sys
from pathlib import Path
from PIL import Image, ImageOps, ImageDraw
import pypdfium2
from pypdf import PdfReader

sys.stdout.reconfigure(encoding='utf-8')
root = Path(__file__).resolve().parent
fixtures = root.parents[1] / 'tests' / 'fixtures' / 'images'
output = Path(sys.argv[1])
def pdf_path(name):
    # Console smoke uses the input stem; package consumer retains the whole source name.
    p = output / (name + '.pdf')
    return p if p.exists() else output / (Path(name).stem + '.pdf')

def render(name, page=0):
    pdf = pypdfium2.PdfDocument(str(pdf_path(name)))
    image = pdf[page].render(scale=120/72).to_pil().convert('RGB')
    pdf.close()
    return image

alpha = render('translucent.tif')
actual = alpha.getpixel((alpha.width//2, alpha.height//2))
assert max(abs(a-b) for a,b in zip(actual,(255,127,127))) <= 3, ('TIFF_ALPHA',actual)
print('TIFF_ALPHA',actual)

transposes = [None, Image.Transpose.FLIP_LEFT_RIGHT, Image.Transpose.ROTATE_180,
              Image.Transpose.FLIP_TOP_BOTTOM, Image.Transpose.TRANSPOSE,
              Image.Transpose.ROTATE_270, Image.Transpose.TRANSVERSE, Image.Transpose.ROTATE_90]
thumbnails=[]
for family in ['jpeg','tiff']:
    for orientation in range(1,9):
        name = f'orientation-{orientation}.jpg' if family=='jpeg' else f'tiff-orientation-{orientation}.tif'
        actual = render(name)
        expected = Image.open(fixtures / ('orientation-1.jpg' if family=='jpeg' else 'quadrants.png')).convert('RGB')
        if transposes[orientation-1] is not None: expected=expected.transpose(transposes[orientation-1])
        assert abs(actual.width-expected.width)<=1 and abs(actual.height-expected.height)<=1,(name,actual.size,expected.size)
        for x,y in [(0.25,0.25),(0.75,0.25),(0.25,0.75),(0.75,0.75)]:
            a=actual.getpixel((int(actual.width*x),int(actual.height*y)))
            b=expected.getpixel((int(expected.width*x),int(expected.height*y)))
            assert max(abs(u-v) for u,v in zip(a,b))<=5,(name,a,b)
        tile=Image.new('RGB',(180,155),'#eeeeee');actual.thumbnail((160,120));tile.paste(actual,(10,25));ImageDraw.Draw(tile).text((5,5),f'{family} orientation {orientation}',fill='black');thumbnails.append(tile)
    print(family,'all 8 orientations match rendered pixel locations')
for name in ['pages-raw.tif','pages-tiff_lzw.tif','pages-tiff_adobe_deflate.tif']:
    assert len(PdfReader(pdf_path(name)).pages)==3
    for page,color in enumerate([(255,0,0),(0,128,0),(0,0,255)]):
        image=render(name,page);actual=image.getpixel((image.width//2,image.height//2))
        assert max(abs(a-b) for a,b in zip(actual,color))<=2,(name,page,actual)
print('TIFF page count and red/green/blue order preserved across raw/LZW/Deflate')
source=(fixtures/'quadrants.jpg').read_bytes()
pdf=PdfReader(pdf_path('quadrants.jpg'))
images=pdf.pages[0]['/Resources']['/XObject'].get_object()
assert any(v.get_object().get('/Filter')=='/DCTDecode' and v.get_object()._data==source for v in images.values()),'JPEG recompressed'
print('JPEG original compressed bytes preserved')
if pdf_path('animated.gif').exists():
    assert len(PdfReader(pdf_path('animated.gif')).pages)==1
    animated=render('animated.gif')
    assert animated.getpixel((animated.width//2,animated.height//2))==(255,0,0),'GIF must show the first red frame, not later blue frame'
    transparent=render('transparent.gif')
    assert transparent.getpixel((0,0))==(255,255,255),'GIF transparency must show PDF white background'
    assert transparent.getpixel((transparent.width//2,transparent.height//2))==(0,255,0)
    print('GIF first frame and transparency preserved')
if pdf_path('attached-pdf.p7s').exists():
    assert pdf_path('attached-pdf.p7s').read_bytes()==pdf_path('nested-pdf.p7s').read_bytes(),'CMS wrappers changed the embedded PDF'
    print('Direct and nested CMS preserve identical PDF bytes')
sheet=Image.new('RGB',(180*8,155*2),'white')
for n,tile in enumerate(thumbnails):sheet.paste(tile,((n%8)*180,(n//8)*155))
sheet.save(output/'orientation-contact-sheet.png')
print('ALL_RENDER_CHECKS_PASSED')
