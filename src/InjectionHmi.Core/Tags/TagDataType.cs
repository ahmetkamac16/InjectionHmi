namespace InjectionHmi.Core.Tags;

/// <summary>
/// Tag'in kaynaktaki veri tipi. Değerler saklanırken hepsi double olarak tutulur;
/// bu bilgi veri sözlüğü ve gösterim biçimi içindir.
/// </summary>
public enum TagDataType
{
    Double = 1,
    Int32 = 2,
    UInt32 = 3,
    Boolean = 4,
}
