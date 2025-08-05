using System.Diagnostics;
using System.IO;
using Microsoft.AspNetCore.Mvc;
using MediaSer.Models;

namespace MediaSer.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly string _mediaPath = Path.Combine(Directory.GetCurrentDirectory(), "Media");
    private readonly string _mediaHlsPath = Path.Combine(Directory.GetCurrentDirectory(), "Media","hls");

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        _logger.LogInformation("Index action called");
        return View();
    }

    public IActionResult Privacy()
    {
        _logger.LogInformation("Privacy action called");
        return View();
    }

    // New action to list all movies
    public IActionResult Movies()
    {
        _logger.LogInformation("Movies action called");

        // Get a list of all .mp4 files in the media directory
        var movieFiles = Directory.GetFiles(_mediaPath, "*.mp4")
                                  .Select(Path.GetFileName)
                                  .ToList();

        // Pass the list of filenames to the view
        return View(movieFiles);
    }

    // Modified Media action to accept an optional fileName parameter
    public IActionResult Media(string fileName = null)
    {
        _logger.LogInformation("Media action called with fileName: {FileName}", fileName);
        ViewData["FileName"] = fileName;
        return View();
    }

    [HttpGet("Home/StreamMedia/{fileName}")]
    public async Task<IActionResult> StreamMedia(string fileName)
    {
        _logger.LogInformation("StreamMedia called for {FileName}", fileName);

        // Validate file extension
        if (!Path.GetExtension(fileName).ToLower().Equals(".mp4"))
        {
            _logger.LogWarning("Invalid file extension for {FileName}", fileName);
            return BadRequest("Only .mp4 files are supported.");
        }

        var filePath = Path.Combine(_mediaPath, fileName);
        if (!System.IO.File.Exists(filePath))
        {
            _logger.LogWarning("Media file not found: {FilePath}", filePath);
            return NotFound("Media file not found.");
        }

        var fileInfo = new FileInfo(filePath);
        long fileLength = fileInfo.Length;
        var rangeHeader = Request.Headers["Range"].ToString();
        string mimeType = "video/mp4";

        var response = new FileStreamResult(new FileStream(filePath, FileMode.Open, FileAccess.Read), mimeType)
        {
            EnableRangeProcessing = true
        };

        if (!string.IsNullOrEmpty(rangeHeader))
        {
            _logger.LogDebug("Processing range request: {RangeHeader}", rangeHeader);
            var range = rangeHeader.Replace("bytes=", "").Split('-');
            long start = long.Parse(range[0]);
            long end = range[1].Length > 0 ? long.Parse(range[1]) : fileLength - 1;

            if (start >= fileLength || end >= fileLength || start > end)
            {
                _logger.LogWarning("Invalid range requested for {FileName}: {RangeHeader}", fileName, rangeHeader);
                return StatusCode(416, "Requested range not satisfiable.");
            }

            long contentLength = end - start + 1;
            Response.StatusCode = 206; // Partial Content
            Response.Headers["Content-Length"] = contentLength.ToString();
            Response.Headers["Content-Range"] = $"bytes {start}-{end}/{fileLength}";
            Response.Headers["Accept-Ranges"] = "bytes";

            var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            stream.Seek(start, SeekOrigin.Begin);
            response.FileStream = new PartialContentStream(stream, contentLength);
        }

        _logger.LogInformation("Streaming media completed: {FileName}", fileName);
        return response;
    }

    [HttpGet("Home/StreamHls/{**fileName}")]
    public async Task<IActionResult> StreamHls(string fileName)
    {
        _logger.LogInformation("StreamHls called for {FileName}", fileName);

        try
        {
            // Validate file extension
            var extension = Path.GetExtension(fileName)?.ToLower();
            if (string.IsNullOrEmpty(extension) || (!extension.Equals(".m3u8") && !extension.Equals(".ts")))
            {
                _logger.LogWarning("Invalid HLS file extension for {FileName}", fileName);
                return BadRequest("Only .m3u8 and .ts files are supported.");
            }

            var filePath = Path.Combine(_mediaHlsPath, fileName.Replace("/", Path.DirectorySeparatorChar.ToString()));
            if (!System.IO.File.Exists(filePath))
            {
                _logger.LogWarning("HLS file not found: {FilePath}", filePath);
                return NotFound($"HLS file not found: {fileName}");
            }

            string mimeType = extension == ".m3u8" ? "application/x-mpegURL" : "video/mp2t";
            _logger.LogInformation("Serving HLS file: {FileName}", fileName);
            return PhysicalFile(filePath, mimeType);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Access denied to HLS file: {FileName}", fileName);
            return StatusCode(StatusCodes.Status403Forbidden, "Access to the requested file is denied.");
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "IO error while accessing HLS file: {FileName}", fileName);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while accessing the file.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while streaming HLS file: {FileName}", fileName);
            return StatusCode(StatusCodes.Status500InternalServerError, "An unexpected error occurred.");
        }
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        _logger.LogInformation("Error action called");
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

// Helper class for range streaming
public class PartialContentStream : Stream
{
    private readonly Stream _baseStream;
    private readonly long _length;
    private long _bytesWritten;

    public PartialContentStream(Stream baseStream, long length)
    {
        _baseStream = baseStream;
        _length = length;
        _bytesWritten = 0;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => _length;
    public override long Position { get => _bytesWritten; set => throw new NotSupportedException(); }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_bytesWritten >= _length) return 0;
        int bytesToRead = (int)Math.Min(count, _length - _bytesWritten);
        int bytesRead = _baseStream.Read(buffer, offset, bytesToRead);
        _bytesWritten += bytesRead;
        return bytesRead;
    }

    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    protected override void Dispose(bool disposing)
    {
        if (disposing) _baseStream.Dispose();
        base.Dispose(disposing);
    }
}
