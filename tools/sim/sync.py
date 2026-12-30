# sync.py <BorrowedLight source folder>: brings the mod's own generator files into the folder run.sh builds in.
import shutil,sys,os
S=os.path.join(os.path.abspath(sys.argv[1]),'')
for f in ('Run/RoomLog.cs','Generation/Director.cs','Generation/LoopGenerator.cs','Logic/LogicData.cs','Logic/LogicExpr.cs','Generation/AbilitySchedule.cs','Generation/GuardianPool.cs','Generation/LoopPlans.cs'): shutil.copy(S+f,'.')
t=open(S+'Logic/RandoDataLoader.cs',encoding='utf-8').read()
a=t.index('            Assembly rando = AppDomain'); b=t.index('            var data = new LogicData();'); t=t[:a]+'            Assembly rando = null;\n'+t[b:]
a=t.index('            string resource = "RandomizerMod.Resources."'); b=t.rindex('        }\n    }')
t=t[:a]+'''            int d = file.IndexOf('.');
            return JToken.Parse(File.ReadAllText("RandomizerMod/RandomizerMod/Resources/" + file.Substring(0, d) + "/" + file.Substring(d + 1)));
'''+t[b:]
open('RandoDataLoader.cs','w').write(t)
m=open(S+'BorrowedLightMod.cs',encoding='utf-8').read()
i=m.index('        private LoopLayout GenerateLayout(int loop)'); g=m[i:m.index('        private static LoopLayout Dreamed(',i)]
s=open('Stub.cs').read()
i=s.index('        private LoopLayout GenerateLayout(int loop)'); s=s[:i]+g+s[s.index('        private static LoopLayout Dreamed(',i):]
st=open(S+'Settings.cs',encoding='utf-8').read()
a=st.index('    public sealed class RoomTally'); tally=st[a:st.index('    public sealed class LoopReport',a)]
i=s.index('    public sealed class RoomTally'); s=s[:i]+tally+s[s.index('public class GlobalSettings'):]
open('Stub.cs','w').write(s)
