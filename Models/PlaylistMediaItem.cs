using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mediaplayerr.Models;

public class PlaylistMediaItem
{
    public int Index { get; set; }
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public string Duration { get; set; }
    public object Source { get; set; }
}
