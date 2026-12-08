namespace QuanLyDien.Domain;

internal enum TariffGroup
{
    SinhHoat
}

internal static class TariffGroupMapping
{
    private const string ResidentialCode = "SINH_HOAT";

    internal static string ToCode(this TariffGroup group) => group switch
    {
        TariffGroup.SinhHoat => ResidentialCode,
        _ => throw new ArgumentOutOfRangeException(nameof(group))
    };

    internal static string ToLabel(this TariffGroup group) => group switch
    {
        TariffGroup.SinhHoat => "Sinh hoạt",
        _ => throw new ArgumentOutOfRangeException(nameof(group))
    };

    internal static TariffGroup FromCode(string code) => code switch
    {
        ResidentialCode => TariffGroup.SinhHoat,
        _ => throw new InvalidOperationException($"Mã nhóm giá không hợp lệ: {code}")
    };
}
