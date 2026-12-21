using MelonLoader;
using Alta.Console;

namespace ATTCustomMod.Server
{
    public sealed class ServerMod : MelonMod
    {
        public override void OnInitializeMelon()
        {
            CommandService.CommandCollection.Collect(typeof(ServerMod).Assembly);
        }

        public override void OnUpdate()
        {
            HouseBuilder.Update();
        }

        public override void OnDeinitializeMelon()
        {
            CommandService.CommandCollection.Unload(typeof(ServerMod).Assembly);
            HouseBuilder.Shutdown();
        }
    }
}
