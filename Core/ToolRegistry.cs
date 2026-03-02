using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NanoBot.Tools;
using NanoBot.Models;

namespace NanoBot.Core
{
    public interface IToolRegistry
    {
        void RegisterTool<T>(T tool) where T : Tool;
        Tool GetTool(string name);
        IEnumerable<Tool> GetAllTools();
        List<ToolDefinition> GetDefinitions();
        Task<JObject> ExecuteAsync(string toolName, JObject parameters);
    }

    public class ToolRegistry : IToolRegistry
    {
        private readonly Dictionary<string, Tool> _tools;

        public ToolRegistry()
        {
            _tools = new Dictionary<string, Tool>();
        }

        public void RegisterTool<T>(T tool) where T : Tool
        {
            _tools[tool.Name] = tool;
        }

        public Tool GetTool(string name)
        {
            return _tools.TryGetValue(name, out var tool) ? tool : null;
        }

        public IEnumerable<Tool> GetAllTools()
        {
            return _tools.Values;
        }

        public List<ToolDefinition> GetDefinitions()
        {
            var definitions = new List<ToolDefinition>();
            foreach (var tool in _tools.Values)
            {
                definitions.Add(new ToolDefinition
                {
                    Function = new ToolFunction
                    {
                        Name = tool.Name,
                        Description = tool.Description,
                        Parameters = tool.Parameters
                    }
                });
            }
            return definitions;
        }

        public async Task<JObject> ExecuteAsync(string toolName, JObject parameters)
        {
            var tool = GetTool(toolName);
            if (tool == null)
            {
                throw new ArgumentException($"Tool '{toolName}' not found");
            }
            return await tool.ExecuteAsync(parameters);
        }
    }
}