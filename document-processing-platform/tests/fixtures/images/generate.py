"""Rebuild small, synthetic image fixtures with Pillow; never uses customer files."""
from pathlib import Path
from PIL import Image, ImageDraw, TiffImagePlugin

root = Path(__file__).parent
image = Image.new('RGB', (120, 60), 'white')
draw = ImageDraw.Draw(image)
draw.rectangle((0, 0, 59, 29), fill='red')
draw.rectangle((60, 0, 119, 29), fill='green')
draw.rectangle((0, 30, 59, 59), fill='blue')
for extension in ['png', 'jpg', 'bmp']:
    image.save(root / f'quadrants.{extension}', dpi=(120, 120))
for orientation in range(1, 9):
    exif = Image.Exif()
    exif[274] = orientation
    image.save(root / f'orientation-{orientation}.jpg', exif=exif, dpi=(120, 120), quality=95)
pages = [Image.new('RGB', (120, 60), color) for color in ['red', 'green', 'blue']]
for compression in ['raw', 'tiff_lzw', 'tiff_adobe_deflate']:
    pages[0].save(root / f'pages-{compression}.tif', save_all=True, append_images=pages[1:], dpi=(120, 120), compression=compression)
mono = image.convert('1')
mono.save(root / 'fax.tif', compression='group4', dpi=(120, 120))
rgba = image.convert('RGBA')
rgba.putpixel((0, 0), (255, 0, 0, 0))
rgba.save(root / 'alpha.png', dpi=(120, 120))
image.save(root / 'deferred.gif')
Image.new('RGB', (120, 60), 'red').save(root / 'animated.gif', save_all=True,
    append_images=[Image.new('RGB', (120, 60), 'blue')], duration=[100, 100], loop=0)
transparent = Image.new('P', (120, 60), 1)
transparent.putpalette([0, 0, 0, 0, 255, 0] + [0] * 762)
transparent.putpixel((0, 0), 0)
transparent.save(root / 'transparent.gif', transparency=0)
translucent = Image.new('RGBA', (120, 60), (255, 0, 0, 128))
translucent.save(root / 'translucent.tif', dpi=(120, 120))
image.save(root / 'missing-resolution-cm.tif', tiffinfo={296: 3})
for orientation in range(1, 9):
    image.save(root / f'tiff-orientation-{orientation}.tif', dpi=(120, 120), tiffinfo={274: orientation})
