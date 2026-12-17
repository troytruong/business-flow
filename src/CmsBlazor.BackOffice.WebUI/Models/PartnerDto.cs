namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors PartnerItemResult -- deliberately excludes PartnerSignature (a bearer credential).
public sealed class PartnerDto
{
    public Guid Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public string PartnerId { get; set; } = string.Empty;
    public string PublicKeyPem { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Scopes { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

// Mirrors PartnerCredentialItemResult -- the one-time reveal from Create/Rotate only.
public sealed class PartnerCredentialDto
{
    public string PartnerId { get; set; } = string.Empty;
    public string PartnerSignature { get; set; } = string.Empty;
    public string PublicKeyPem { get; set; } = string.Empty;
}

public sealed class CreatePartnerRequestDto
{
    public string PartnerId { get; set; } = string.Empty;
    public string PartnerSecret { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Scopes { get; set; } = string.Empty;
}

public sealed class UpdatePartnerRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Scopes { get; set; } = string.Empty;
}

public sealed class RotatePartnerSecretRequestDto
{
    public string PartnerSecret { get; set; } = string.Empty;
}

public sealed class SetPartnerStatusRequestDto
{
    public bool IsActive { get; set; }
}
