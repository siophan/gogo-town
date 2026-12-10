using Core.Actors.Components;
using Core.Level.InitData;

namespace GGT.Recovery.States
{
    public static class RestoredTagInitDataCodex
    {
        [Restores("Core.Level.InitData.TagInitData", "Apply")]
        public static void Apply(TagInitData self, int targetId)
        {
            var tags = TagInitData.__f_m_tags(self);
            TagsComponent.AddTags(targetId, tags);
        }
    }
}
