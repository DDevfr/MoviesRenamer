namespace MoviesRenamer.Core;

public static class LanguagesByCountry
{
    public static readonly List<VideoLanguage> ByEnglishCountryNames =
    [
        new() { Code = "Argentina", Langue = "Espagnol" },
        new() { Code = "Belgium", Langue = "Français" },
        new() { Code = "China", Langue = "Chinois" },
        new() { Code = "Croatia", Langue = "Croate" },
        new() { Code = "Czech Republic", Langue = "Tchèque" },
        new() { Code = "Denmark", Langue = "Danois" },
        new() { Code = "Estonia", Langue = "Estonien" },
        new() { Code = "Finland", Langue = "Finnois" },
        new() { Code = "France", Langue = "Français" },
        new() { Code = "Germany", Langue = "Allemand" },
        new() { Code = "Hong Kong", Langue = "Chinois" },
        new() { Code = "Hungary", Langue = "Hongrois" },
        new() { Code = "Iceland", Langue = "Islandais" },
        new() { Code = "Indonesia", Langue = "Indonésien" },
        new() { Code = "Iran", Langue = "Persan" },
        new() { Code = "Ireland", Langue = "Anglais" },
        new() { Code = "Israel", Langue = "Hébreu" },
        new() { Code = "Italy", Langue = "Italien" },
        new() { Code = "Japan", Langue = "Japonais" },
        new() { Code = "Kazakhstan", Langue = "Kazakh" },
        new() { Code = "Latvia", Langue = "Letton" },
        new() { Code = "Mongolia", Langue = "Mongol" },
        new() { Code = "Netherlands", Langue = "Néerlandais" },
        new() { Code = "New Zealand", Langue = "Anglais" },
        new() { Code = "Norway", Langue = "Norvégien" },
        new() { Code = "Peru", Langue = "Espagnol" },
        new() { Code = "Poland", Langue = "Polonais" },
        new() { Code = "Portugal", Langue = "Portugais" },
        new() { Code = "Romania", Langue = "Roumain" },
        new() { Code = "Russia", Langue = "Russe" },
        new() { Code = "Slovakia", Langue = "Slovaque" },
        new() { Code = "South Korea", Langue = "Coréen" },
        new() { Code = "Spain", Langue = "Espagnol" },
        new() { Code = "Sweden", Langue = "Suédois" },
        new() { Code = "Thailand", Langue = "Thai" },
        new() { Code = "Turkey", Langue = "Turc" },
        new() { Code = "United Kingdom", Langue = "Anglais" },
        new() { Code = "United States", Langue = "Anglais" },
        new() { Code = "Vietnam", Langue = "Vietnamien" }
    ];

    // Liste de langues supplémentaires non standardisés aux format Teste libres avec acronyme etc..
    public static readonly List<VideoLanguage> FreeTextLanguages =
    [
        new() { Code = "Afrikaans", Langue = "Afrikaans" },
        new() { Code = "Arabic", Langue = "Arabe" },
        new() { Code = "Anglais", Langue = "Anglais" },
        new() { Code = "English", Langue = "Anglais" },
        new() { Code = "British", Langue = "Anglais" },
        new() { Code = "ENG VO", Langue = "Anglais" },
        new() { Code = "VOA", Langue = "Anglais" },
        new() { Code = "VA", Langue = "Anglais" },

        new() { Code = "Brazilian", Langue = "Portugais" },

        new() { Code = "Bulgarian", Langue = "Bulgare" },

        new() { Code = "Chinese", Langue = "Chinois" },
        new() { Code = "Chinois", Langue = "Chinois" },

        new() { Code = "Czech", Langue = "Tchèque" },

        new() { Code = "Danois", Langue = "Danois" },
        new() { Code = "Danish", Langue = "Danois" },

        new() { Code = "Dutch", Langue = "Néerlandais" },

        new() { Code = "Espagnol", Langue = "Espagnol" },
        new() { Code = "Espagne", Langue = "Espagnol" },
        new() { Code = "Spanish", Langue = "Espagnol" },

        new() { Code = "Francaise", Langue = "Français" },
        new() { Code = "Francais", Langue = "Français" },
        new() { Code = "Français", Langue = "Français" },
        new() { Code = "Québécois", Langue = "Québécois" },
        new() { Code = "Canadien", Langue = "Québécois" },
        new() { Code = "French (VFQ)", Langue = "Québécois" },
        new() { Code = "French VFQ", Langue = "Québécois" },
        new() { Code = "French (Canada)", Langue = "Québécois" },
        new() { Code = "French Canadian", Langue = "Québécois" },
        new() { Code = "French (CA)", Langue = "Québécois" },
        new() { Code = "French CA", Langue = "Québécois" },
        new() { Code = "French (QC)", Langue = "Québécois" },
        new() { Code = "French QC", Langue = "Québécois" },
        new() { Code = "TrueFrench", Langue = "Français" },
        new() { Code = "Français VFQ", Langue = "Québécois" },
        new() { Code = "VFF", Langue = "Français" },
        new() { Code = "VFQ", Langue = "Québécois" },
        new() { Code = "VOQ", Langue = "Québécois" },
        new() { Code = "VOFR", Langue = "Français" },
        new() { Code = "TrueFR", Langue = "Français" },
        new() { Code = "VOF", Langue = "Français" },
        new() { Code = "VFI", Langue = "Français" },
        new() { Code = "VFB", Langue = "Français" },
        new() { Code = "FR", Langue = "Français" },
        new() { Code = "VF", Langue = "Français" },
        new() { Code = "VQ", Langue = "Québécois" },
        new() { Code = "QC", Langue = "Québécois" },
        new() { Code = "French", Langue = "Français" }, // Pour permettre de détecter le québécois dans French(QC) etc...

        new() { Code = "Filipino", Langue = "Filipino" },
        new() { Code = "Georgian", Langue = "Géorgien" },
        new() { Code = "German", Langue = "Allemand" },
        new() { Code = "Deutsch", Langue = "Allemand" },
        new() { Code = "Hindi", Langue = "Hindi" },

        new() { Code = "Italian", Langue = "Italien" },
        new() { Code = "Italien", Langue = "Italien" },
        new() { Code = "Italiano", Langue = "Italien" },

        new() { Code = "Icelandic", Langue = "Islandais" },

        new() { Code = "Japonais", Langue = "Japonais" },
        new() { Code = "Japanese", Langue = "Japonais" },

        new() { Code = "Korean", Langue = "Coréen" },
        new() { Code = "Lithuanian", Langue = "Lituanien" },
        new() { Code = "Mandarin", Langue = "Chinois" },
        new() { Code = "Mongolian", Langue = "Mongol" },
        new() { Code = "Nepali", Langue = "Népalais" },
        new() { Code = "Persian", Langue = "Persan" },
        new() { Code = "Polish", Langue = "Polonais" },

        new() { Code = "Portugais", Langue = "Portugais" },
        new() { Code = "Portuguese", Langue = "Portugais" },
        
        new() { Code = "Russian", Langue = "Russe" },
        new() { Code = "Soviet Union", Langue = "Russe" },
        new() { Code = "Union Soviétique", Langue = "Russe" },
        new() { Code = "URSS", Langue = "Russe" },

        new() { Code = "Sebian", Langue = "Serbe" },
        new() { Code = "Slovak", Langue = "Slovaque" },
        new() { Code = "Swedish", Langue = "Suédois" },

        new() { Code = "Tamil", Langue = "Tamoul" },
        new() { Code = "Turkish", Langue = "Turc" }
    ];

}
