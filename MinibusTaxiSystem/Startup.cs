using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(MinibusTaxiSystem.Startup))]
namespace MinibusTaxiSystem
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
