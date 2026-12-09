namespace ExpenseTracker.Core.Accounts;

// Bank codes of Bosnia and Herzegovina, checked on 2026-12-08.
// The Central Bank (CBBH) keeps the catalog of codes but does not publish it in full, so each row
// names the public source that shows an account number of that bank. A code without a source is not
// added: the user can type the bank name (US-ACC-02/AC2). Not found: KIB banka, Razvojna banka FBiH.
//
// Sources:
//   CBBH     https://cbbh.ba/content/DownloadAttachment/?id=9c82370b-1856-4eb8-a65b-4c3d5a8c6948&langTag=bs
//            (participants of the foreign currency clearing, 2024-12-05)
//   FMF      https://www.fmf.gov.ba/Content/Read/racun-id-broj
//   PUF      https://www.pufbih.ba/v1/public/upload/zakoni/2f01a-precisceni-pravilnik-o-nacinu-uplate-pripadnosti-i-raspodjele-javnih-prihoda-u-fbih-precisceni-novi.pdf
//            (consolidated up to Official Gazette FBiH 83/21)
//   PURS     https://poreskaupravars.org/devizno-poslovanje/
//   Sparkasse https://www.sparkasse.ba/bs/o-nama/osnovne-informacije
//   Addiko   https://www.addiko-fbih.ba/o-nama/o-banci/osnovne-informacije/
//   Ziraat   http://ziraatbank.ba/bs/obavijest-o-racunima-za-zbirne-uplate-8 (notice from 2024)
public static partial class BankCatalog
{
    private static readonly IReadOnlyList<Bank> BosniaAndHerzegovina =
    [
        // Federation of BiH
        new("BA", "101", "Privredna banka Sarajevo"),   // FMF, PUF
        new("BA", "102", "Union banka"),                // FMF, PUF
        new("BA", "132", "NLB Banka"),                  // PUF
        new("BA", "134", "ASA Banka"),                  // CBBH, FMF, PUF
        new("BA", "141", "Bosna Bank International"),   // CBBH, PUF
        new("BA", "154", "Intesa Sanpaolo Banka"),      // FMF, PUF
        new("BA", "161", "Raiffeisen Bank"),            // PUF
        new("BA", "186", "ZiraatBank BH"),              // Ziraat
        new("BA", "194", "ProCredit Bank"),             // CBBH
        new("BA", "199", "Sparkasse Bank"),             // Sparkasse, PUF
        new("BA", "306", "Addiko Bank"),                // Addiko, PUF
        new("BA", "338", "UniCredit Bank"),             // PUF

        // Republika Srpska
        new("BA", "551", "UniCredit Bank"),             // PURS
        new("BA", "552", "Addiko Bank"),                // PURS
        new("BA", "554", "Naša banka"),                 // CBBH, PURS
        new("BA", "555", "Nova banka"),                 // PURS, PUF
        new("BA", "562", "NLB Banka"),                  // PURS
        new("BA", "567", "Atos Bank"),                  // CBBH, PURS
        new("BA", "571", "Banka Poštanska štedionica"), // CBBH, PURS
        new("BA", "572", "MF banka"),                   // CBBH, PURS
    ];
}
