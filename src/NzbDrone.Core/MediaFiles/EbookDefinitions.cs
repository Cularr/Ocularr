using System.Collections.Immutable;
using MimeDetective.Storage;

namespace NzbDrone.Core.MediaFiles
{
    public static class EbookDefinitions
    {
        public static ImmutableArray<Definition> All() =>
            [
                .. Epub(),
                .. Mobi(),
                .. Azw(),
                .. Azw3(),
                .. Cbz(),
                .. Cbr(),
                .. Cb7()
            ];

        public static ImmutableArray<Definition> Epub() => [
                new()
                {
                    File = new()
                    {
                        Extensions = ["epub"],
                        MimeType = "application/epub+zip",
                        Categories =
                        [
                            Category.Compressed,
                            Category.Archive,
                            Category.Document
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(0, "50 4B 03 04"),
                        StringSegment.Create("APPLICATION/EPUB+ZIP")
                    }.ToSignature()
                },
                new()
                {
                    File = new()
                    {
                        Extensions = ["epub"],
                        MimeType = "application/epub+zip",
                        Categories =
                        [
                            Category.Compressed,
                            Category.Archive,
                            Category.Document
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(0, "50 4B 03 04"),
                        PrefixSegment.Create(30, "6D 69 6D 65 74 79 70 65")
                    }.ToSignature()
                }
            ];

        public static ImmutableArray<Definition> Mobi() => [
                new()
                {
                    File = new()
                    {
                        Extensions = ["mobi", "prc"],
                        MimeType = "application/x-mobipocket-ebook",
                        Categories =
                        [
                            Category.Document
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(60, "42 4F 4F 4B 4D 4F 42 49")
                    }.ToSignature()
                }
            ];

        public static ImmutableArray<Definition> Azw() => [
                new()
                {
                    File = new()
                    {
                        Extensions = ["azw"],
                        MimeType = "application/vnd.amazon.ebook",
                        Categories =
                        [
                            Category.Document
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(60, "42 4F 4F 4B 4D 4F 42 49")
                    }.ToSignature()
                }
            ];

        public static ImmutableArray<Definition> Azw3() => [
                new()
                {
                    File = new()
                    {
                        Extensions = ["azw3", "kf8"],
                        MimeType = "application/vnd.amazon.ebook",
                        Categories =
                        [
                            Category.Document
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(60, "42 4F 4F 4B 4D 4F 42 49")
                    }.ToSignature()
                }
            ];

        public static ImmutableArray<Definition> Cbz() => [
                new()
                {
                    File = new()
                    {
                        Extensions = ["cbz"],
                        MimeType = "application/vnd.comicbook+zip",
                        Categories =
                        [
                            Category.Compressed,
                            Category.Archive,
                            Category.Image
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(0, "50 4B 03 04")
                    }.ToSignature()
                },
                new()
                {
                    File = new()
                    {
                        Extensions = ["cbz"],
                        MimeType = "application/vnd.comicbook+zip",
                        Categories =
                        [
                            Category.Compressed,
                            Category.Archive,
                            Category.Image
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(0, "50 4B 05 06")
                    }.ToSignature()
                }
            ];

        public static ImmutableArray<Definition> Cbr() => [
                new()
                {
                    File = new()
                    {
                        Extensions = ["cbr"],
                        MimeType = "application/vnd.comicbook-rar",
                        Categories =
                        [
                            Category.Compressed,
                            Category.Archive,
                            Category.Image
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(0, "52 61 72 21 1A 07 00")
                    }.ToSignature()
                },
                new()
                {
                    File = new()
                    {
                        Extensions = ["cbr"],
                        MimeType = "application/vnd.comicbook-rar",
                        Categories =
                        [
                            Category.Compressed,
                            Category.Archive,
                            Category.Image
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(0, "52 61 72 21 1A 07 01 00")
                    }.ToSignature()
                }
            ];

        public static ImmutableArray<Definition> Cb7() => [
                new()
                {
                    File = new()
                    {
                        Extensions = ["cb7"],
                        MimeType = "application/x-cb7",
                        Categories =
                        [
                            Category.Compressed,
                            Category.Archive,
                            Category.Image
                        ]
                    },
                    Signature = new Segment[]
                    {
                        PrefixSegment.Create(0, "37 7A BC AF 27 1C")
                    }.ToSignature()
                }
            ];
    }
}
