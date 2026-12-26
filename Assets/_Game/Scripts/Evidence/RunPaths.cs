using System;
using System.IO;
namespace Ember
{
    public static class RunPaths
    {
        public static readonly string Root = Environment.GetEnvironmentVariable("EMBER_OUT")
            ?? Path.Combine(UnityEngine.Application.temporaryCachePath, "Ember-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"));
    }
}
