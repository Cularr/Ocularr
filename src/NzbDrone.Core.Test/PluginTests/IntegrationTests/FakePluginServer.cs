using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace NzbDrone.Core.Test.PluginTests.IntegrationTests
{
    public class FakePluginServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly ConcurrentDictionary<string, Func<HttpListenerRequest, FakeResponse>> _routes = new();

        public FakePluginServer()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            Port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();

            _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
            _listener.Prefixes.Add($"http://localhost:{Port}/");
            _listener.Start();

            Task.Run(Listen);
        }

        public int Port { get; }

        public string Url => $"http://127.0.0.1:{Port}";

        public string OtherOriginUrl => $"http://localhost:{Port}";

        public ConcurrentQueue<(string Url, string Authorization)> Requests { get; } = new();

        public void Add(string path, Func<HttpListenerRequest, FakeResponse> handler)
        {
            _routes[path] = handler;
        }

        public void AddJson(string path, string json)
        {
            Add(path, _ => FakeResponse.Json(json));
        }

        public static byte[] CreatePackage(params string[] entries)
        {
            using var stream = new MemoryStream();

            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                foreach (var entry in entries)
                {
                    using var output = zip.CreateEntry(entry).Open();

                    if (entry.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                    {
                        output.Write(File.ReadAllBytes(typeof(FakePluginServer).Assembly.Location));
                    }
                    else
                    {
                        using var writer = new StreamWriter(output);
                        writer.Write("plugin");
                    }
                }
            }

            return stream.ToArray();
        }

        public void Dispose()
        {
            _listener.Close();
        }

        private async Task Listen()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;

                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception)
                {
                    return;
                }

                try
                {
                    var request = context.Request;
                    Requests.Enqueue((request.Url.ToString(), request.Headers["Authorization"]));

                    var response = _routes.TryGetValue(request.Url.PathAndQuery, out var handler)
                        ? handler(request)
                        : new FakeResponse { StatusCode = 404 };

                    context.Response.StatusCode = response.StatusCode;
                    context.Response.ContentType = response.ContentType;
                    context.Response.RedirectLocation = response.Location;

                    foreach (var header in response.Headers)
                    {
                        context.Response.Headers[header.Key] = header.Value;
                    }

                    await context.Response.OutputStream.WriteAsync(response.Body);
                }
                catch (Exception)
                {
                    context.Response.StatusCode = 500;
                }
                finally
                {
                    context.Response.Close();
                }
            }
        }
    }

    public class FakeResponse
    {
        public int StatusCode { get; set; } = 200;
        public string ContentType { get; set; } = "application/octet-stream";
        public byte[] Body { get; set; } = Array.Empty<byte>();
        public string Location { get; set; }
        public Dictionary<string, string> Headers { get; set; } = new();

        public static FakeResponse Json(string json)
        {
            return new FakeResponse { ContentType = "application/json", Body = Encoding.UTF8.GetBytes(json) };
        }

        public static FakeResponse Redirect(string location)
        {
            return new FakeResponse { StatusCode = 302, Location = location };
        }
    }
}
