using System.Xml;
using System.Xml.Linq;
using Barry.Cli.Enums;
using Barry.Cli.Models;

namespace Barry.Cli.Services;

public static class WifiProfileParser
{
    public static WifiPasswordResult Password(string profileXml)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(profileXml);
        }
        catch (XmlException ex)
        {
            return new(WifiPasswordStatus.Failed, Error: ex.Message);
        }

        var sharedKey = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "sharedKey");
        var key = sharedKey?.Elements().FirstOrDefault(e => e.Name.LocalName == "keyMaterial")?.Value;
        if (string.IsNullOrEmpty(key))
            return new(WifiPasswordStatus.None);

        var isProtected = sharedKey!.Elements().FirstOrDefault(e => e.Name.LocalName == "protected")?.Value;
        if (string.Equals(isProtected, "true", StringComparison.OrdinalIgnoreCase))
            return new(WifiPasswordStatus.Protected);

        return new(WifiPasswordStatus.Found, key);
    }
}
