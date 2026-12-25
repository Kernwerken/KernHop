using System.Drawing.Imaging;
using Svg;

if (args.Length != 2)
    throw new ArgumentException("Usage: BrandingRenderer <master.svg> <output.png>");

SvgDocument document = SvgDocument.Open<SvgDocument>(Path.GetFullPath(args[0]));
if (document.ViewBox.Width != document.ViewBox.Height || document.ViewBox.Width <= 0)
    throw new InvalidDataException("The icon master must have a square viewBox.");

// Large enough to scale down cleanly to every Windows icon size.
const int RENDER_SIZE = 1024;
using Bitmap bitmap = document.Draw(RENDER_SIZE, RENDER_SIZE);
string destination = Path.GetFullPath(args[1]);
Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
bitmap.Save(destination, ImageFormat.Png);
Console.WriteLine($"Rendered single SVG master to {destination}");