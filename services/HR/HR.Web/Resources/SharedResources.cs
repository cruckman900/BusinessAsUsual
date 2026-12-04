namespace HR.Web.Resources
{
    /// <summary>
    /// Marker class used by <see cref="Microsoft.Extensions.Localization.IStringLocalizer{SharedResources}"/>
    /// to resolve the HR module's shared resource catalog (SharedResources.*.resx) in this
    /// folder. Mirrors the convention established in BusinessAsUsual.Web.Resources.SharedResources
    /// (and CRM.Web/Finance.Web's equivalents) so ResourcesPath does not need to be set and
    /// satellite resource lookup works via SDK defaults.
    /// </summary>
    public class SharedResources
    {
    }
}
