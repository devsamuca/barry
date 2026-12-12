using Barry.Cli.Enums;
using Barry.Cli.Services;

namespace Barry.Cli.Tests.Services;

public sealed class WifiProfileParserTests
{
    private static string Profile(string security) => $"""
        <?xml version="1.0"?>
        <WLANProfile xmlns="http://www.microsoft.com/networking/WLAN/profile/v1">
          <name>Home</name>
          <MSM>
            <security>
              <authEncryption>
                <authentication>WPA2PSK</authentication>
                <encryption>AES</encryption>
              </authEncryption>
              {security}
            </security>
          </MSM>
        </WLANProfile>
        """;

    [Fact]
    public void Reads_plaintext_key()
    {
        var xml = Profile("<sharedKey><keyType>passPhrase</keyType><protected>false</protected><keyMaterial>hunter2</keyMaterial></sharedKey>");

        var result = WifiProfileParser.Password(xml);

        Assert.Equal(WifiPasswordStatus.Found, result.Status);
        Assert.Equal("hunter2", result.Password);
    }

    [Fact]
    public void Encrypted_key_is_protected()
    {
        var xml = Profile("<sharedKey><keyType>passPhrase</keyType><protected>true</protected><keyMaterial>01000000D08C9DDF</keyMaterial></sharedKey>");

        var result = WifiProfileParser.Password(xml);

        Assert.Equal(WifiPasswordStatus.Protected, result.Status);
        Assert.Null(result.Password);
    }

    [Fact]
    public void Profile_without_shared_key_has_no_password()
    {
        var result = WifiProfileParser.Password(Profile(""));

        Assert.Equal(WifiPasswordStatus.None, result.Status);
    }

    [Fact]
    public void Invalid_xml_fails()
    {
        var result = WifiProfileParser.Password("<not xml");

        Assert.Equal(WifiPasswordStatus.Failed, result.Status);
    }
}
