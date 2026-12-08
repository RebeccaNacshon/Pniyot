using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pniyot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFullTextSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // פקודות DDL של Full-Text לא יכולות לרוץ בתוך טרנזקציה, ולכן suppressTransaction.
            // מוגן בתנאי, כך שהסכמה עדיין נפרסת על SQL Server בלי רכיב ה-Full-Text
            // (ה-API רץ אז עם Search:Mode = Like). ראו docs/adr/007-full-text-search.md.
            migrationBuilder.Sql("""
                IF FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = 'PniyotCatalog')
                        EXEC('CREATE FULLTEXT CATALOG PniyotCatalog');

                    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Requests'))
                        EXEC('CREATE FULLTEXT INDEX ON dbo.Requests (Title LANGUAGE 1033, OrganizationName LANGUAGE 1033)
                              KEY INDEX PK_Requests ON PniyotCatalog
                              WITH CHANGE_TRACKING = AUTO, STOPLIST = OFF');
                END
                """, suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Requests'))
                    EXEC('DROP FULLTEXT INDEX ON dbo.Requests');
                IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = 'PniyotCatalog')
                    EXEC('DROP FULLTEXT CATALOG PniyotCatalog');
                """, suppressTransaction: true);
        }
    }
}
