using System;
using System.Reflection;
using ElementKit;

namespace Element.Application.Mods;

/// <summary>One kind of element a mod draws: its class and how players see it.</summary>
internal sealed class ElementClass
{
  public ElementClass(string modId, Type type, ElementAttribute info)
  {
    ModId = modId;
    Type = type;
    Info = info;
    HasEditor = OverlayElement.HasEditor(type);
    HasToolbar = OverlayElement.HasToolbar(type);
  }

  public string ModId { get; }
  public Type Type { get; }
  public ElementAttribute Info { get; }

  /// <summary>Whether it has an editing screen: its class writes <c>Editor</c>. Without one it has no Edit button.</summary>
  public bool HasEditor { get; }

  /// <summary>Whether its class writes its own toolbar.</summary>
  public bool HasToolbar { get; }

  /// <summary>Built with a newer ElementKit than this Element's: it can't be drawn until Element is updated.</summary>
  public bool NeedsNewerElement => Info.BuiltWith > Kit.ApiVersion;

  /// <summary>What layouts save: <c>ModId/key</c>.</summary>
  public string FullKey => ModId + "/" + Info.Key;

  /// <summary>A new instance, not yet bound; null with <paramref name="error"/> when its constructor failed.</summary>
  public OverlayElement Create(out Exception error)
  {
    error = null;
    try
    {
      return (OverlayElement)Activator.CreateInstance(Type, true);
    }
    catch (Exception exception)
    {
      error = exception is TargetInvocationException { InnerException: not null } wrapped
        ? wrapped.InnerException
        : exception;
      return null;
    }
  }
}
