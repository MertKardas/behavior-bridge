using System.Collections.Generic;

// Plain public-field DTOs: the pipeline serializes them as the command's JSON result.
namespace Sharkadius.BehaviorBridge
{
    public class GraphDto
    {
        public string path;
        public string name;
        public List<NodeDto> nodes = new();
        public List<VariableDto> variables = new();
    }

    public class NodeDto
    {
        public string id;
        public string type;
        public string name;
        public float x;
        public float y;
        public List<FieldDto> fields = new();
        public List<PortDto> ports = new();
    }

    public class FieldDto
    {
        public string name;
        public string type;
        public string value;
        public string variableId;
    }

    public class PortDto
    {
        public string name;
        public bool input;
        public List<string> connections = new();
    }

    public class VariableDto
    {
        public string id;
        public string name;
        public string type;
        public string value;
    }

    public class NodeTypeDto
    {
        public string name;
        public string type;
        public string category;
        public string description;
        public List<FieldDto> fields = new();
    }
}
