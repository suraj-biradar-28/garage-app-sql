using FluentValidation;
using GarageApp.Api.DTOs;

namespace GarageApp.Api.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty().Matches(@"^[0-9+\-\s]{7,20}$").WithMessage("Enter a valid phone number.");
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).WithMessage("Password must be at least 8 characters.");
        RuleFor(x => x.Role).Must(r => r is "Customer" or "GarageOwner").WithMessage("Role must be Customer or GarageOwner.");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class CreateGarageRequestValidator : AbstractValidator<CreateGarageRequest>
{
    public CreateGarageRequestValidator()
    {
        RuleFor(x => x.GarageName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty().Matches(@"^[0-9+\-\s]{7,20}$");
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.State).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Pincode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}

public class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.GarageId).GreaterThan(0);
        RuleFor(x => x.CustomerLatitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.CustomerLongitude).InclusiveBetween(-180, 180);
    }
}

public class ArrivalConfirmRequestValidator : AbstractValidator<ArrivalConfirmRequest>
{
    public ArrivalConfirmRequestValidator()
    {
        RuleFor(x => x.CustomerLatitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.CustomerLongitude).InclusiveBetween(-180, 180);
    }
}

public class SubmitReviewRequestValidator : AbstractValidator<SubmitReviewRequest>
{
    public SubmitReviewRequestValidator()
    {
        RuleFor(x => x.BookingId).GreaterThan(0);
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Comment).MaximumLength(1000);
    }
}
