using Mono.Cecil;
using System.Security.Cryptography;
using System.Text.Json;
var root=Path.GetFullPath(args[0]);var output=Path.GetFullPath(args[1]);
var unity="/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents";
var framework=unity+"/Resources/Scripting/UnityReferenceAssemblies/unity-4.8-api";
var resolver=new SelfResolver();
foreach(var dir in new[]{output,root+"/AuxiliaryFiles/GameAssemblies",root+"/ExportedProject/Assets/Plugins",root+"/ExportedProject/Library/ScriptAssemblies",framework,framework+"/Facades",unity+"/Resources/Scripting/Managed/UnityEngine",unity+"/Resources/Scripting/Managed"})resolver.AddSearchDirectory(dir);
using var system=AssemblyDefinition.ReadAssembly(framework+"/System.dll",new ReaderParameters{AssemblyResolver=resolver});
var typeNames=new[]{"System.Collections.Generic.Queue`1","System.Collections.Generic.Stack`1"};
foreach(var name in typeNames)if(system.MainModule.GetType(name)==null)throw new Exception("Type definition absent in target System.dll: "+name);
var records=new List<object>();
foreach(var typeName in typeNames)foreach(var file in new[]{"DWC.Core.public.dll","DWC.Core.compat.dll"}) {
 var path=Path.Combine(output,file);string before=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
 using var assembly=AssemblyDefinition.ReadAssembly(path,new ReaderParameters{AssemblyResolver=resolver});resolver.Self=assembly;
 var mod=assembly.MainModule;var refs=mod.GetTypeReferences().Where(t=>t.FullName==typeName).ToArray();
 if(refs.Any(t=>t.Scope.Name!="mscorlib"&&t.Scope.Name!="System"))throw new Exception("Unexpected collection scope for "+typeName+": "+file);
 var changed=refs.Where(t=>t.Scope.Name=="mscorlib").ToArray();
 if(changed.Length>0){var correct=mod.ImportReference(system.MainModule.GetType(typeName));foreach(var reference in changed)reference.Scope=correct.Scope;var tmp=path+".scoped";assembly.Write(tmp);File.Move(tmp,path,true);}
 records.Add(new{file,beforeSha256=before,afterSha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))),type=typeName,from="mscorlib",to=system.Name.FullName,changedTypeReferences=changed.Length,targetFrameworkEvidence=framework+"/System.dll"});resolver.Self=null;
 using var check=AssemblyDefinition.ReadAssembly(path);if(check.MainModule.GetTypeReferences().Any(t=>t.FullName==typeName&&t.Scope.Name!="System"))throw new Exception("Collection type scope remains unresolved: "+file);
}
File.WriteAllText(Path.Combine(output,"framework-scope-normalization.json"),JsonSerializer.Serialize(new{scope="Isolated compile and patch inputs only; no original game methods added or changed",records},new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine("Normalized Queue<T>/Stack<T> reference scopes against actual Unity 4.8 System.dll; shared assemblies untouched");
sealed class SelfResolver:DefaultAssemblyResolver {
 public AssemblyDefinition? Self;
 public override AssemblyDefinition Resolve(AssemblyNameReference name,ReaderParameters parameters) => Self!=null&&name.Name==Self.Name.Name?Self:base.Resolve(name,parameters);
}
