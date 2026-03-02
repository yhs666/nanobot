using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace NanoBot.Tools
{
    public abstract class Tool
    {
        public abstract string Name { get; }
        public abstract string Description { get; }
        public abstract Dictionary<string, object> Parameters { get; }

        public abstract Task<JObject> ExecuteAsync(JObject parameters);
    }
}