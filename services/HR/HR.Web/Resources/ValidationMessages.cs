using System.Globalization;
using System.Reflection;
using System.Resources;

namespace HR.Web.Resources
{
    /// <summary>
    /// Strongly-typed accessor for ValidationMessages.resx / ValidationMessages.{culture}.resx.
    /// Hand-authored to replicate the shape that ResXFileCodeGenerator normally produces
    /// (static string properties backed by a <see cref="ResourceManager"/>), because DataAnnotations'
    /// <c>ErrorMessageResourceType</c>/<c>ErrorMessageResourceName</c> pattern requires a type with
    /// public static properties returning string - it cannot use <see cref="Microsoft.Extensions.Localization.IStringLocalizer{T}"/>
    /// directly. Keep this file's property names in sync with the resource keys in ValidationMessages.resx.
    /// </summary>
    public static class ValidationMessages
    {
        private static readonly ResourceManager ResourceManager =
            new ResourceManager("HR.Web.Resources.ValidationMessages", typeof(ValidationMessages).GetTypeInfo().Assembly);

        /// <summary>
        /// Gets or sets the culture to use when resolving resources. When null, the current UI culture is used.
        /// </summary>
        public static CultureInfo? Culture { get; set; }

        private static string GetString(string name) => ResourceManager.GetString(name, Culture) ?? name;

        public static string DepartmentForm_Validation_NameRequired => GetString(nameof(DepartmentForm_Validation_NameRequired));
        public static string DepartmentForm_Validation_NameLength => GetString(nameof(DepartmentForm_Validation_NameLength));
        public static string DepartmentForm_Validation_DescriptionLength => GetString(nameof(DepartmentForm_Validation_DescriptionLength));
        public static string DepartmentForm_Validation_CodeLength => GetString(nameof(DepartmentForm_Validation_CodeLength));
        public static string DepartmentForm_Validation_LocationLength => GetString(nameof(DepartmentForm_Validation_LocationLength));
        public static string DepartmentForm_Validation_CostCenterLength => GetString(nameof(DepartmentForm_Validation_CostCenterLength));

        public static string EmployeeForm_Validation_FirstNameRequired => GetString(nameof(EmployeeForm_Validation_FirstNameRequired));
        public static string EmployeeForm_Validation_FirstNameLength => GetString(nameof(EmployeeForm_Validation_FirstNameLength));
        public static string EmployeeForm_Validation_LastNameRequired => GetString(nameof(EmployeeForm_Validation_LastNameRequired));
        public static string EmployeeForm_Validation_LastNameLength => GetString(nameof(EmployeeForm_Validation_LastNameLength));
        public static string EmployeeForm_Validation_EmailRequired => GetString(nameof(EmployeeForm_Validation_EmailRequired));
        public static string EmployeeForm_Validation_EmailInvalid => GetString(nameof(EmployeeForm_Validation_EmailInvalid));
        public static string EmployeeForm_Validation_PersonalEmailInvalid => GetString(nameof(EmployeeForm_Validation_PersonalEmailInvalid));
        public static string EmployeeForm_Validation_PhoneInvalid => GetString(nameof(EmployeeForm_Validation_PhoneInvalid));
        public static string EmployeeForm_Validation_JobTitleRequired => GetString(nameof(EmployeeForm_Validation_JobTitleRequired));
        public static string EmployeeForm_Validation_StatusRequired => GetString(nameof(EmployeeForm_Validation_StatusRequired));
    }
}
