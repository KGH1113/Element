using System;
using System.Collections.Generic;
using UnityEngine;

namespace Element.Application.Rendering;

internal interface IRenderOverlay
{
  IEnumerable<Canvas> Canvases();
}
