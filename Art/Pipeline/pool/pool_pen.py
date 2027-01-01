"""고양이 당구의 붓: 단위(당구대의 1 이나 그림의 1)로 말하고, 크게 그려 줄인다. y 는 위로. 먹선은 면의 바깥으로 두른다.

pillow 만 쓴다. 난수는 씨앗을 정한 것만 쓴다. 명암과 그라데이션이 없는 납작한 색이다 (Docs/art-style-guide.md).
"""
import math

from PIL import Image, ImageChops, ImageDraw

SMOOTH = 4
INK = (0x26, 0x20, 0x24, 255)
WHITE = (255, 255, 255, 255)


def rgb(code, alpha=255):
    return tuple(int(code[i:i + 2], 16) for i in (0, 2, 4)) + (alpha,)


def mix(a, b, share):
    return tuple(round(a[i] + (b[i] - a[i]) * share) for i in range(4))


def circle(x, y, rx, ry=None, start=0.0, end=360.0, count=96):
    ry = rx if ry is None else ry
    return [(x + rx * math.cos(math.radians(start + (end - start) * i / count)), y + ry * math.sin(math.radians(start + (end - start) * i / count))) for i in range(count + 1)]


def smooth(points, count=12):
    """점들을 지나는 부드러운 선 (Catmull-Rom)."""
    out = []
    for i in range(len(points) - 1):
        a = points[max(i - 1, 0)]
        b, c = points[i], points[i + 1]
        d = points[min(i + 2, len(points) - 1)]
        for k in range(count):
            t = k / count
            out.append(tuple(0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in (0, 1)))
    return out + [points[-1]]


class Pen:
    """그림 한 장. left, bottom 은 왼아래의 자리, ppu 는 1 단위의 픽셀이다."""

    def __init__(self, width, height, ppu, left=0.0, bottom=0.0, under=INK):
        self.size = (width, height)
        self.ppu = ppu
        self.left = left
        self.bottom = bottom

        # 투명한 곳의 색은 가장자리의 색과 같아야 줄일 때 다른 색의 테가 안 생긴다
        self.im = Image.new("RGBA", (width * SMOOTH, height * SMOOTH), under[:3] + (0,))

    def px(self, points):
        k = self.ppu * SMOOTH
        return [((x - self.left) * k, self.im.height - (y - self.bottom) * k) for x, y in points]

    def mask(self, *shapes):
        """면들의 합. 면은 점의 목록이거나, 굵기를 붙인 선 ("line", 점, 굵기) 이다."""
        mask = Image.new("L", self.im.size, 0)
        d = ImageDraw.Draw(mask)
        for shape in shapes:
            if shape[0] == "line":
                self.stroke(d, shape[1], shape[2])
            else:
                d.polygon(self.px(shape), 255)
        return mask

    def stroke(self, d, points, width):
        loop = self.px(points)
        w = width * self.ppu * SMOOTH
        for a, b in zip(loop, loop[1:]):
            far = math.hypot(b[0] - a[0], b[1] - a[1]) or 1.0
            nx, ny = -(b[1] - a[1]) / far * w / 2, (b[0] - a[0]) / far * w / 2
            d.polygon([(a[0] + nx, a[1] + ny), (b[0] + nx, b[1] + ny), (b[0] - nx, b[1] - ny), (a[0] - nx, a[1] - ny)], 255)
        for x, y in loop:
            d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), 255)

    def fill(self, mask, color, clip=None):
        if clip is not None:
            mask = ImageChops.multiply(mask, clip)
        if color[3] < 255:
            mask = mask.point(lambda v: v * color[3] // 255)
        self.im = Image.composite(Image.new("RGBA", self.im.size, color[:3] + (255,)), self.im, mask) if color[3] == 255 else self.blend(mask, color)

    def blend(self, mask, color):
        layer = Image.new("RGBA", self.im.size, color[:3] + (0,))
        layer.putalpha(mask)
        return Image.alpha_composite(self.im, layer)

    def flat(self, color, *shapes, clip=None):
        self.fill(self.mask(*shapes), color, clip)

    def inked(self, color, line, *shapes, ink=INK, clip=None):
        """먹선을 두른 면. 먹선은 면의 바깥이다."""
        outer = []
        for shape in shapes:
            if shape[0] == "line":
                outer.append(("line", shape[1], shape[2] + line * 2))
            else:
                outer += [shape, ("line", list(shape) + [shape[0]], line * 2)]
        self.flat(ink, *outer, clip=clip)
        self.flat(color, *shapes, clip=clip)

    def done(self):
        return self.im.resize(self.size, Image.BOX)


def rounded(left, bottom, right, top, radius):
    out = []
    for x, y, start in ((right - radius, top - radius, 0), (left + radius, top - radius, 90), (left + radius, bottom + radius, 180), (right - radius, bottom + radius, 270)):
        out += circle(x, y, radius, start=start, end=start + 90, count=16)
    return out
