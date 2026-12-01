using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KutuphaneTakip.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Ayarlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Anahtar = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Deger = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ayarlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kitaplar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ISBN = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    Barkod = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                    Yazar = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    YayinEvi = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    BasimYili = table.Column<int>(type: "INTEGER", nullable: true),
                    SayfaSayisi = table.Column<int>(type: "INTEGER", nullable: true),
                    Kategori = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Dil = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    RafKonumu = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Aciklama = table.Column<string>(type: "TEXT", nullable: true),
                    KapakYolu = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Kaynak = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    ToplamKopya = table.Column<int>(type: "INTEGER", nullable: false),
                    MevcutKopya = table.Column<int>(type: "INTEGER", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kitaplar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciAdi = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    ParolaHash = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ParolaSalt = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    AdSoyad = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Rol = table.Column<int>(type: "INTEGER", nullable: false),
                    SonGirisTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Uyeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UyeTipi = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Soyad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    TcKimlik = table.Column<string>(type: "TEXT", maxLength: 11, nullable: true),
                    OgrenciNo = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Sinif = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    Birim = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    Adres = table.Column<string>(type: "TEXT", nullable: true),
                    KayitTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UyelikBitisTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Notlar = table.Column<string>(type: "TEXT", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uyeler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Oduncler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KitapId = table.Column<int>(type: "INTEGER", nullable: false),
                    UyeId = table.Column<int>(type: "INTEGER", nullable: false),
                    VerilisTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SonTeslimTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IadeTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    UzatmaSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    Notlar = table.Column<string>(type: "TEXT", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Oduncler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Oduncler_Kitaplar_KitapId",
                        column: x => x.KitapId,
                        principalTable: "Kitaplar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Oduncler_Uyeler_UyeId",
                        column: x => x.UyeId,
                        principalTable: "Uyeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Cezalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UyeId = table.Column<int>(type: "INTEGER", nullable: false),
                    OduncId = table.Column<int>(type: "INTEGER", nullable: true),
                    Tutar = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    GecikmeGunu = table.Column<int>(type: "INTEGER", nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", nullable: true),
                    OdendiMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    OdemeTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    AktifMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cezalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cezalar_Oduncler_OduncId",
                        column: x => x.OduncId,
                        principalTable: "Oduncler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Cezalar_Uyeler_UyeId",
                        column: x => x.UyeId,
                        principalTable: "Uyeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Ayarlar",
                columns: new[] { "Id", "Aciklama", "AktifMi", "Anahtar", "Deger", "GuncellemeTarihi", "OlusturmaTarihi" },
                values: new object[,]
                {
                    { 1, "Varsayılan ödünç verme süresi (gün)", true, "OduncSuresiGun", "14", null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, "Bir üyenin aynı anda alabileceği en fazla kitap sayısı", true, "MaksimumKitapSayisi", "3", null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, "Geciken her gün için uygulanacak ceza tutarı (TL)", true, "GunlukCezaTutari", "5", null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, "Bir ödünç kaydının en fazla kaç kez uzatılabileceği", true, "MaksimumUzatmaSayisi", "2", null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 5, "Uygulama arayüz teması (Light / Dark)", true, "Tema", "Light", null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ayarlar_Anahtar",
                table: "Ayarlar",
                column: "Anahtar",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cezalar_OduncId",
                table: "Cezalar",
                column: "OduncId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cezalar_UyeId",
                table: "Cezalar",
                column: "UyeId");

            migrationBuilder.CreateIndex(
                name: "IX_Kitaplar_Ad",
                table: "Kitaplar",
                column: "Ad");

            migrationBuilder.CreateIndex(
                name: "IX_Kitaplar_Barkod",
                table: "Kitaplar",
                column: "Barkod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kitaplar_ISBN",
                table: "Kitaplar",
                column: "ISBN",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_KullaniciAdi",
                table: "Kullanicilar",
                column: "KullaniciAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Oduncler_Durum",
                table: "Oduncler",
                column: "Durum");

            migrationBuilder.CreateIndex(
                name: "IX_Oduncler_KitapId",
                table: "Oduncler",
                column: "KitapId");

            migrationBuilder.CreateIndex(
                name: "IX_Oduncler_SonTeslimTarihi",
                table: "Oduncler",
                column: "SonTeslimTarihi");

            migrationBuilder.CreateIndex(
                name: "IX_Oduncler_UyeId",
                table: "Oduncler",
                column: "UyeId");

            migrationBuilder.CreateIndex(
                name: "IX_Uyeler_Ad_Soyad",
                table: "Uyeler",
                columns: new[] { "Ad", "Soyad" });

            migrationBuilder.CreateIndex(
                name: "IX_Uyeler_OgrenciNo",
                table: "Uyeler",
                column: "OgrenciNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Uyeler_TcKimlik",
                table: "Uyeler",
                column: "TcKimlik",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Ayarlar");

            migrationBuilder.DropTable(
                name: "Cezalar");

            migrationBuilder.DropTable(
                name: "Kullanicilar");

            migrationBuilder.DropTable(
                name: "Oduncler");

            migrationBuilder.DropTable(
                name: "Kitaplar");

            migrationBuilder.DropTable(
                name: "Uyeler");
        }
    }
}
