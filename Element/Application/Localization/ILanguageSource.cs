namespace Element.Application.Localization;

/// <summary>The language Element should be shown in now.</summary>
internal interface ILanguageSource
{
  Language Current { get; }
}
