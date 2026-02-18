using System;
using System.Threading.Tasks;

using Windows.ApplicationModel;

namespace WindowsNoRebootOnUpdate.Services;

public class UpdateManager
{
    public async Task<bool> IsUpdateAvailableAsync()
    {
        Package package = Package.Current;

        // This checks the source (Store or AppInstaller URI) for a newer version
        PackageUpdateAvailabilityResult result = await package.CheckUpdateAvailabilityAsync();

        return result.Availability == PackageUpdateAvailability.Available ||
               result.Availability == PackageUpdateAvailability.Required;
    }

    public async Task StartUpdateAsync()
    {

        PackageUpdateAvailabilityResult result = await Package.Current.CheckUpdateAvailabilityAsync();

        if (result.Availability == PackageUpdateAvailability.Available ||
            result.Availability == PackageUpdateAvailability.Required)
        {
            await Package.Current.CheckUpdateAvailabilityAsync();
        }
    }
}
