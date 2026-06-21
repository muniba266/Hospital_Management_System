using System;
using System.ComponentModel.DataAnnotations;

namespace HMS.Models
{
    /// <summary>
    /// Abstract base class — demonstrates ABSTRACTION + ENCAPSULATION.
    /// Every person in the system (Patient, Doctor, Staff) inherits from this.
    /// </summary>
    public abstract class Person
    {
        [Required, StringLength(100)]
        public string FullName { get; set; }

        [Required, StringLength(15, MinimumLength = 15)]
        [RegularExpression(@"^\d{5}-\d{7}-\d$", ErrorMessage = "CNIC must be in format XXXXX-XXXXXXX-X")]
        public string CNIC { get; set; }

        [Required, StringLength(15)]
        public string ContactNumber { get; set; }

        [StringLength(100), EmailAddress]
        public string Email { get; set; }

        // Polymorphic method — every subclass overrides this
        public abstract string GetDisplayInfo();

        // Computed property
        public virtual string GetRoleType() => "Person";
    }
}
