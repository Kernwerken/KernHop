using System.Drawing;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using System.Xml.Linq;
using Xunit;

namespace KernHop.Tests
{
    public sealed class AppBrandingTests
    {
        #region Test Methods
        [Fact]
        public void MasterIsTheKernKInOneGradientOnAWhiteTile()
        {
            XDocument document = LoadMaster();
            XNamespace svg = "http://www.w3.org/2000/svg";
            Assert.Equal("0 0 100 100", (string?)document.Root!.Attribute("viewBox"));
            Assert.Empty(document.Descendants(svg + "image"));
            Assert.Empty(document.Descendants(svg + "circle"));
            Assert.Equal("#FFFFFF", (string?)Assert.Single(document.Descendants(svg + "rect")).Attribute("fill"));
            XElement mark = Assert.Single(document.Descendants(svg + "g"));
            Assert.Equal("url(#hopBlue)", (string?)mark.Attribute("fill"));
            Assert.Equal(["M4 13L20 3V35L45 3H63L18 60H4Z", "M33 47L43.26 34L63 60H43Z"],
                         mark.Elements(svg + "path").Select(path => (string)path.Attribute("d")!)
                        );
            Assert.Equal(["#0071FF", "#00BFE1"],
                         document.Descendants(svg + "stop").Select(stop => (string)stop.Attribute("stop-color")!)
                        );
        }

        [Fact]
        public void RenderedMarkRunsFromBlueAtTheBottomLeftToCyanAtTheTopRight()
        {
            Color bottomLeft = SampleMark(AppBranding.Logo, 7, 57);
            Color topRight = SampleMark(AppBranding.Logo, 56, 5);
            AssertNear(Color.FromArgb(0x00, 0x71, 0xFF), bottomLeft);
            AssertNear(Color.FromArgb(0x00, 0xBF, 0xE1), topRight);

            // The narrow gap between the two parts of the K keeps the tile's white.
            AssertWhiteBackground(SampleMark(AppBranding.Logo, 36, 40));
        }

        [Fact]
        public void EveryWindowsSizeShowsBothPartsOfTheMark()
        {
            foreach (Bitmap frame in ReadFrames())
            {
                using (frame)
                {
                    foreach ((double x, double y) in new[] { (11.0, 40.0), (45.0, 52.0) })
                    {
                        Color pixel = SampleMark(frame, x, y);
                        Assert.True(pixel.A == 255 && pixel.B > 200 && pixel.R < 110,
                                    $"The mark is not clear at {x},{y} in the {frame.Width}px frame: {pixel}."
                                   );
                    }
                }
            }
        }

        [Fact]
        public void IconResourceContainsAllWindowsSizes()
        {
            using Stream? stream =
                typeof(AppBranding).Assembly.GetManifestResourceStream(AppBranding.ICON_RESOURCE_NAME);
            Assert.NotNull(stream);
            using BinaryReader reader = new BinaryReader(stream);
            Assert.Equal(0, reader.ReadUInt16());
            Assert.Equal(1, reader.ReadUInt16());
            ushort count = reader.ReadUInt16();
            List<int> sizes = new List<int>();
            for (int index = 0; index < count; index++)
            {
                byte width = reader.ReadByte();
                byte height = reader.ReadByte();
                Assert.Equal(width, height);
                sizes.Add(width == 0 ? 256 : width);
                reader.ReadBytes(14);
            }

            Assert.Equal(new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 }, sizes);
        }

        [Fact]
        public void WindowsIconFramesFillTheirCanvasWithBalancedPadding()
        {
            foreach (Bitmap image in ReadFrames())
            {
                using Bitmap owned = image;
                int size = image.Width;
                int left = image.Width;
                int top = image.Height;
                int right = -1;
                int bottom = -1;
                for (int y = 0; y < image.Height; y++)
                {
                    for (int x = 0; x < image.Width; x++)
                    {
                        // The same threshold as the icon builder, so the thin see-through border counts.
                        if (image.GetPixel(x, y).A < 16)
                            continue;

                        left = Math.Min(left, x);
                        top = Math.Min(top, y);
                        right = Math.Max(right, x);
                        bottom = Math.Max(bottom, y);
                    }
                }

                Assert.Equal(size, image.Height);

                // Fractional edge coverage rounds to whole pixels at tiny taskbar sizes.
                Assert.True(right - left + 1 >= Math.Floor(size * .99),
                            $"The {size}px frame has excessive horizontal padding."
                           );
                Assert.True(bottom - top + 1 >= Math.Floor(size * .98),
                            $"The {size}px frame has excessive vertical padding."
                           );
                Assert.InRange(Math.Abs(left - (image.Width - 1 - right)), 0, 1);
                Assert.InRange(Math.Abs(top - (image.Height - 1 - bottom)), 0, 1);

                // The authentic tile radius has fractional corner coverage in the
                // 16px frame. Preserve that antialiasing, not an opaque square.
                int cornerCoverage = size == 16 ? 24 : 0;
                Assert.InRange(image.GetPixel(0, 0).A, 0, cornerCoverage);
                Assert.InRange(image.GetPixel(size - 1, 0).A, 0, cornerCoverage);
                Assert.InRange(image.GetPixel(0, size - 1).A, 0, cornerCoverage);
                Assert.InRange(image.GetPixel(size - 1, size - 1).A, 0, cornerCoverage);
                AssertWhiteBackground(image.GetPixel(size / 2, size / 10));
            }
        }

        [Fact]
        public void PreviewArtworkIsExactlyTheLargestGeneratedWindowsFrame()
        {
            using Stream stream =
                typeof(AppBranding).Assembly.GetManifestResourceStream(AppBranding.ICON_RESOURCE_NAME)!;
            using BinaryReader reader = new BinaryReader(stream);
            reader.ReadBytes(4);
            ushort count = reader.ReadUInt16();
            stream.Position = 6 + 16 * (count - 1) + 8;
            int length = reader.ReadInt32();
            int offset = reader.ReadInt32();
            stream.Position = offset;
            byte[] iconPng = reader.ReadBytes(length);
            using Stream logo = typeof(AppBranding).Assembly.GetManifestResourceStream(AppBranding.LOGO_RESOURCE_NAME)!;
            using MemoryStream png = new MemoryStream();
            logo.CopyTo(png);
            Assert.Equal(iconPng, png.ToArray());
        }

        [Fact]
        public void EmbeddedArtworkLoadsWithoutExternalFiles()
        {
            Assert.NotEqual(IntPtr.Zero, AppBranding.Icon.Handle);
            Bitmap logo = AppBranding.Logo;
            Assert.Equal(logo.Width, logo.Height);
            Assert.True(logo.Width >= 256);
            Assert.Equal(0, logo.GetPixel(0, 0).A);
            Assert.Equal(0, logo.GetPixel(logo.Width - 1, logo.Height - 1).A);
            AssertWhiteBackground(logo.GetPixel(logo.Width / 2, logo.Height / 20));
            Assert.True(logo.GetPixel(logo.Width / 2, logo.Height / 2).A > 0);
        }

        [Fact]
        public void EveryApplicationWindowUsesTheSharedBranding()
        {
            Type[] formTypes = typeof(AppBranding)
                .Assembly.GetTypes()
                .Where(type => !type.IsAbstract && typeof(Form).IsAssignableFrom(type))
                .ToArray();
            Assert.NotEmpty(formTypes);
            Assert.All(formTypes, type => Assert.True(typeof(BrandedForm).IsAssignableFrom(type), type.Name));
            RunOnStaThread(() =>
                           {
                               ServerProfile[] profiles = new[]
                               {
                                   new ServerProfile
                                   {
                                       Name = "Public",
                                       ServerAddress = "public"
                                   }
                               };
                               using MainForm main = TestApplication.CreateMainForm();
                               using ProfilesForm networks = new ProfilesForm(profiles);
                               using PublicSignInForm login = TestApplication.CreateSignInForm("rustdesk.exe");
                               foreach (Form? form in new Form[]
                                        {
                                            main,
                                            networks,
                                            login
                                        })
                               {
                                   Assert.Same(AppBranding.Icon, form.Icon);
                                   Assert.True(form.ShowIcon);
                               }

                               Assert.Empty(main.Controls.Find("ApplicationLogo", true));

                               // Windows draws the shared icon in the real caption, not a second bitmap control.
                               Assert.Empty(main.Controls.Find("TitleBarIcon", true));
                           }
                          );
        }
        #endregion

        #region Methods
        private static XDocument LoadMaster() =>
            XDocument.Load(Path.Combine(AppContext.BaseDirectory, "BrandingMaster.svg"));

        // Coordinates of the K itself, before the master places it on the tile.
        private static Color SampleMark(Bitmap image, double x, double y) =>
            image.GetPixel((int)((9.5 + 1.22 * x) * image.Width / 100), (int)((11.5 + 1.22 * y) * image.Height / 100));

        private static void AssertNear(Color expected, Color actual)
        {
            Assert.Equal(255, actual.A);
            Assert.InRange(actual.R, expected.R - 12, expected.R + 12);
            Assert.InRange(actual.G, expected.G - 12, expected.G + 12);
            Assert.InRange(actual.B, expected.B - 12, expected.B + 12);
        }

        private static List<Bitmap> ReadFrames()
        {
            using Stream stream =
                typeof(AppBranding).Assembly.GetManifestResourceStream(AppBranding.ICON_RESOURCE_NAME)!;
            using BinaryReader reader = new BinaryReader(stream);
            reader.ReadBytes(4);
            ushort count = reader.ReadUInt16();
            List<Bitmap> frames = [];
            for (int index = 0; index < count; index++)
            {
                stream.Position = 6 + 16 * index + 8;
                int length = reader.ReadInt32();
                int offset = reader.ReadInt32();
                stream.Position = offset;
                using MemoryStream png = new MemoryStream(reader.ReadBytes(length));
                using Bitmap source = new Bitmap(png);
                frames.Add(new Bitmap(source));
            }
            return frames;
        }

        private static void AssertWhiteBackground(Color pixel)
        {
            Assert.Equal(255, pixel.A);
            Assert.True(pixel.R >= 248 && pixel.G >= 248 && pixel.B >= 248);
        }

        private static void RunOnStaThread(Action action)
        {
            Exception? failure = null;
            Thread thread = new Thread(() =>
                                       {
                                           try
                                           {
                                               action();
                                           }
                                           catch (Exception error)
                                           {
                                               failure = error;
                                           }
                                       }
                                      )
            {
                IsBackground = true
            };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "Form construction timed out.");
            if (failure is not null)
                ExceptionDispatchInfo.Capture(failure).Throw();
        }
        #endregion
    }
}