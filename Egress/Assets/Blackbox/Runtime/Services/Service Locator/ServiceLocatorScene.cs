namespace Blackbox.Runtime.Services.Service_Locator {
    public class ServiceLocatorScene : SLBootstrapper{
        protected override void Bootstrap() {
            Container.ConfigureForScene();
        }
    }
}