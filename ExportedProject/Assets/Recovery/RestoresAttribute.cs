using System;
namespace GGT.Recovery {
    // Marks a public static method as the restored body of DWC.Core's `type`.`method`.
    // Recovery/tools/RuntimePatch binds it by exact signature: instance methods take the
    // declaring type as their first parameter (by ref for structs); generic declaring types
    // map their generic parameters to the helper's leading method generic parameters.
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class RestoresAttribute : Attribute {
        public RestoresAttribute(string type, string method) { Type = type; Method = method; }
        // Optional named target selector; the binder distinguishes absence from false.
        public bool IsStatic { get; set; }
        public string Type { get; }
        public string Method { get; }
    }
}
