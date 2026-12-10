using Core.Managers;
using Core.Platform.Steam;
using Cpp2ILInjected;

namespace Core.Platform;

public class PlatformController : Singleton<PlatformController>
{
	private IPlatform m_platform;

	public IPlatform Platform => m_platform;

	public void Init()
	{
		SteamPlatform platform = new SteamPlatform();
		m_platform = platform;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		}
	}

	private IPlatform GetPlatform()
	{
		return new SteamPlatform();
	}
}
