using System.ComponentModel;
using System.Net.Http;
using CmlLib.Core.Auth.Microsoft;
using XboxAuthNet.XboxLive;

namespace FrostClient.Core;

public static class ErrorText
{
    public static string For(Exception error)
    {
        for (Exception? e = error; e != null; e = e.InnerException)
        {
            switch (e)
            {
                case JEAuthException { StatusCode: 403 }:
                    return "Minecraft services refused this app ID. It must be approved by Mojang (aka.ms/mce-reviewappid). See README.";
                case JEAuthException { StatusCode: 404 }:
                    return "This Microsoft account has no Minecraft: Java Edition profile. Check that it owns the game and has a player name.";
                case JEAuthException { StatusCode: 429 }:
                    return "Too many sign-in attempts. Wait a few minutes and try again.";
                case XboxAuthException x when x.Error?.Contains("2148916233") == true:
                    return "This Microsoft account has no Xbox profile yet. Create one at xbox.com, then sign in again.";
                case XboxAuthException x when x.Error?.Contains("2148916238") == true:
                    return "This is a child account. An adult must add it to a Microsoft family group first.";
                case HttpRequestException:
                    return "Network problem. Check your internet connection and press Play again; finished files are kept.";
                case UnauthorizedAccessException:
                    return "Windows denied access to a file. Choose another game directory or close programs using it.";
                case Win32Exception:
                    return "Java could not be started. Clear the Java path in Settings to use the managed runtime.";
                case IOException io:
                    return $"File error (check free disk space): {io.Message}";
            }
            if (e.GetType().Name.StartsWith("Msal") && e.Message.Contains("cancel", StringComparison.OrdinalIgnoreCase))
                return "Sign-in was cancelled.";
        }
        return error.Message;
    }
}
