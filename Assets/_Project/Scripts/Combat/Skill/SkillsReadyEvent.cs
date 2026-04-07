using System.Collections.Generic;

namespace Match3.Combat
{
    public struct SkillsReadyEvent
    {
        public List<SkillInstance> Skills;
        public SkillExecutor       Executor;
    }
}
