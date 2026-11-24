using System;
using System.Collections.Generic;
using System.Linq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public interface IComicPdfSafety
    {
        bool IsDocumentSafe(PdfDocument document);
    }

    public class ComicPdfSafety : IComicPdfSafety
    {
        private const int MaxPageTreeNodes = 20_000;

        private readonly IComicPdfStreamDecoder _decoder;
        private readonly IComicPdfTokenizer _tokenizer;

        public ComicPdfSafety(IComicPdfStreamDecoder decoder, IComicPdfTokenizer tokenizer)
        {
            _decoder = decoder;
            _tokenizer = tokenizer;
        }

        public bool IsDocumentSafe(PdfDocument document)
        {
            IToken Resolve(IToken token) => token is IndirectReferenceToken reference ? document.Structure.GetObject(reference.Data).Data : token;

            if (!document.Structure.Catalog.CatalogDictionary.TryGet(NameToken.Create("Pages"), out var root))
            {
                return false;
            }

            var scan = new ComicPdfContentScan(Resolve, _decoder, _tokenizer);
            var pending = new Stack<PageTreeNode>();
            var visited = new HashSet<IndirectReference>();
            var nodes = 0;
            pending.Push(new PageTreeNode(root, 0, null));

            while (pending.Count > 0)
            {
                var (token, depth, inherited) = pending.Pop();

                if (token is IndirectReferenceToken reference && !visited.Add(reference.Data))
                {
                    return false;
                }

                if (++nodes > MaxPageTreeNodes || depth > 64 || Resolve(token) is not DictionaryToken node)
                {
                    return false;
                }

                var resources = node.TryGet(NameToken.Create("Resources"), out var own) && Resolve(own) is DictionaryToken ownResources ? ownResources : inherited;

                if (node.TryGet(NameToken.Create("Kids"), out var kids))
                {
                    if (Resolve(kids) is not ArrayToken array)
                    {
                        return false;
                    }

                    foreach (var kid in array.Data)
                    {
                        pending.Push(new PageTreeNode(kid, depth + 1, resources));
                    }
                }
                else if (!IsPageContentSafe(node, resources, Resolve, scan))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsPageContentSafe(DictionaryToken page, DictionaryToken resources, Func<IToken, IToken> resolve, ComicPdfContentScan scan)
        {
            var streams = new List<StreamToken>();

            if (page.TryGet(NameToken.Create("Contents"), out var contents))
            {
                switch (resolve(contents))
                {
                    case StreamToken stream:
                        streams.Add(stream);
                        break;
                    case ArrayToken array:
                        streams.AddRange(array.Data.Select(resolve).OfType<StreamToken>());
                        break;
                }
            }

            if (streams.Count > ComicPdfContentScan.MaxStreamsPerPage)
            {
                return false;
            }

            scan.StartPage();

            foreach (var stream in streams)
            {
                if (scan.GetCost(stream, resources, new HashSet<StreamToken>(ReferenceEqualityComparer.Instance)) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private sealed record PageTreeNode(IToken Node, int Depth, DictionaryToken Resources);
    }
}
