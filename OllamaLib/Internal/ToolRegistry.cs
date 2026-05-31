namespace OllamaLib.Internal
{
    internal sealed class ToolRegistry : IToolRegistry
    {
        private readonly Dictionary<string, ITool> _tools = [];

        public bool HasTools => _tools.Count > 0;

        public void Register(ITool tool)
        {
            _tools[tool.Name] = tool;
        }

        public void Unregister(string name)
        {
            _ = _tools.Remove(name);
        }

        public void Clear()
        {
            _tools.Clear();
        }

        public ITool? Find(string name)
        {
            return _tools.TryGetValue(name, out ITool? t) ? t : null;
        }

        public IToolRegistry Filter(IReadOnlyList<string> allowedNames)
        {
            if (allowedNames.Count == 0)
            {
                return this;
            }

            ToolRegistry filtered = new();
            foreach (string name in allowedNames)
            {
                if (_tools.TryGetValue(name, out ITool? tool))
                {
                    filtered.Register(tool);
                }
            }

            return filtered;
        }

        public string ToJsonArrayString()
        {
            JsonArray arr = [];
            foreach (ITool tool in _tools.Values)
            {
                if (JsonObject.Parse(tool.ParameterSchema) is not JsonObject parameter)
                {
                    continue;
                }

                arr.Add(new JsonObject
                {
                    ["type"] = "function",
                    ["function"] = new JsonObject
                    {
                        ["name"] = tool.Name,
                        ["description"] = tool.Description,
                        ["parameters"] = parameter.DeepClone()
                    }
                });
            }

            return arr.ToJsonString();
        }
    }
}