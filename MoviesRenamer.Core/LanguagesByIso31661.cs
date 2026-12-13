namespace MoviesRenamer.Core;

public static class LanguagesByIso31661
{
    // Codes pays ISO 3166-1 alpha-2 conformes : la langue correspond réellement à une langue
    // officielle du pays (mapping pays de production -> langue principale).
    public static readonly List<VideoLanguage> Iso3166 =
    [
        new() { Code = "AR", Langue = "Espagnol" }, // Argentine
        new() { Code = "BE", Langue = "Français" }, // Belgique
        new() { Code = "BG", Langue = "Bulgare" }, // Bulgarie
        new() { Code = "CN", Langue = "Chinois" },
        new() { Code = "CZ", Langue = "Tchèque" },
        new() { Code = "EE", Langue = "Estonien" },
        new() { Code = "ES", Langue = "Espagnol" },
        new() { Code = "DE", Langue = "Allemand" },
        new() { Code = "DK", Langue = "Danois" },
        new() { Code = "FI", Langue = "Finnois" },
        new() { Code = "FR", Langue = "Français" },
        new() { Code = "GB", Langue = "Anglais" },
        new() { Code = "GE", Langue = "Géorgien" }, // Géorgie (le code ISO 639-1 du géorgien est "KA")
        new() { Code = "HK", Langue = "Chinois" },
        new() { Code = "HR", Langue = "Croate" },
        new() { Code = "HU", Langue = "Hongrois" },
        new() { Code = "ID", Langue = "Indonésien" },
        new() { Code = "IE", Langue = "Anglais" }, //Irlande
        new() { Code = "IL", Langue = "Hébreu" },
        new() { Code = "IR", Langue = "Persan" },
        new() { Code = "IS", Langue = "Islandais" },
        new() { Code = "IT", Langue = "Italien" },
        new() { Code = "JP", Langue = "Japonais" },
        new() { Code = "KR", Langue = "Coréen" },
        new() { Code = "KZ", Langue = "Kazakh" },
        new() { Code = "LT", Langue = "Lituanien" }, // Lituanie
        new() { Code = "LV", Langue = "Letton" },
        new() { Code = "MN", Langue = "Mongol" },
        new() { Code = "NL", Langue = "Néerlandais" },
        new() { Code = "NO", Langue = "Norvégien" },
        new() { Code = "NZ", Langue = "Anglais" },
        new() { Code = "PE", Langue = "Espagnol" },
        new() { Code = "PL", Langue = "Polonais" },
        new() { Code = "PT", Langue = "Portugais" },
        new() { Code = "RO", Langue = "Roumain" },
        new() { Code = "RU", Langue = "Russe" },
        new() { Code = "SE", Langue = "Suédois" },
        new() { Code = "SK", Langue = "Slovaque" },
        new() { Code = "TH", Langue = "Thai" },
        new() { Code = "TR", Langue = "Turc" },
        new() { Code = "US", Langue = "Anglais" },
        new() { Code = "VN", Langue = "Vietnamien" }
    ];

    // Codes à 2 lettres qui ne sont PAS des mappings ISO 3166-1 pays -> langue officielle conformes :
    // - codes ISO 639-1 valides mais sans équivalent pays (EN, EL, HE, HI, KA, KK, KU, TA, ZH, ZU)
    // - codes pays ISO 3166-1 valides, mais réutilisés ici pour leur sens ISO 639-1, sans lien
    //   avec la langue officielle réelle du pays (AM, BN, BS, NE, SL, SR, TK, TL)
    // - "SU", code réservé historique (ex-URSS), non attribué dans l'ISO 3166-1 actuelle
    // - "UK", non officiellement attribué en ISO 3166-1 (le vrai code du Royaume-Uni est "GB")
    public static readonly List<VideoLanguage> Iso3166NonConformes =
    [
        new() { Code = "AM", Langue = "Amharique" }, // "AM" = pays Arménie, mais utilisé ici comme code langue ISO 639-1 (amharique)
        new() { Code = "BN", Langue = "Bangali" }, // "BN" = pays Brunei, mais utilisé ici comme code langue ISO 639-1 (bangali)
        new() { Code = "BS", Langue = "Bosniaque" }, // "BS" = pays Bahamas, mais utilisé ici comme code langue ISO 639-1 (bosniaque)
        new() { Code = "EL", Langue = "Grec" },
        new() { Code = "EN", Langue = "Anglais" },
        new() { Code = "HE", Langue = "Hébreu" },
        new() { Code = "HI", Langue = "Hindi" },
        new() { Code = "KA", Langue = "Géorgien" },
        new() { Code = "KK", Langue = "Kazakh" },
        new() { Code = "KU", Langue = "Kurde" },
        new() { Code = "NE", Langue = "Népalais" }, // "NE" = pays Niger, mais utilisé ici comme code langue ISO 639-1 (népalais)
        new() { Code = "SL", Langue = "Slovene" }, // "SL" = pays Sierra Leone, mais utilisé ici comme code langue ISO 639-1 (slovène)
        new() { Code = "SR", Langue = "Serbe" }, // "SR" = pays Suriname, mais utilisé ici comme code langue ISO 639-1 (serbe)
        new() { Code = "SU", Langue = "Russe" }, // Code réservé historique (URSS)
        new() { Code = "TA", Langue = "Tamoul" },
        new() { Code = "TK", Langue = "Turkmène" }, // "TK" = pays Tokelau, mais utilisé ici comme code langue ISO 639-1 (turkmène)
        new() { Code = "TL", Langue = "Tagalog" }, // "TL" = pays Timor-Leste, mais utilisé ici comme code langue ISO 639-1 (tagalog)
        new() { Code = "UK", Langue = "Ukrainien" }, // Code ISO 639-1, ambigu avec l'usage informel "UK" pour le Royaume-Uni (dont le vrai code ISO 3166-1 est "GB")
        new() { Code = "ZH", Langue = "Chinois" },
        new() { Code = "ZU", Langue = "Zoulou" }
    ];
}
