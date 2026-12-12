namespace DentalClinic.Application.Identity;

public interface IClinicEntitlement
{
    bool Allows(Guid clinicId, DateTimeOffset at);
}
