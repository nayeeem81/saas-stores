using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lib.Store.Data.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncIdentityAppModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000003-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "3c65ef79-573a-4315-b866-6aa1ee55ece9", "AQAAAAIAAYagAAAAECro4svEWvMQlTe1Cr/Od6YI7u7aKvPj6zXDB8O5U8jfy4HrmN9vzjQm5B/fkPbOeA==", "25a342ba-0031-471c-9483-9f2772e9ab2f" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000004-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "dcbc2752-5ebc-4d55-a73c-b1fb9e00a078", "AQAAAAIAAYagAAAAECHfxkB+e2B2loW5QdVtEL5MKVrAnqBfAJsd70Sb5ms5vOn29Y6bsXDJVLJm50eLeg==", "47ce43a9-6325-4919-8650-4141a8991994" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000005-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "644c96e8-c896-42f5-9da0-c181cd1ee452", "AQAAAAIAAYagAAAAENTd5L9ZafPl1XxfyyppzT0VRAUkLwqnedsO6BGs8e+6qWk53o8jQ/5tFN2wworyDQ==", "42dede4d-4be8-4c2b-8b36-92bb6a9b17f8" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000006-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "2c3ea3be-8646-4dbb-aa1f-370d54f6e549", "AQAAAAIAAYagAAAAENLK0UtVm9c3MR6QYNbm0mgZ85YDlaoqHmpYyFNgRyYjXn5BFao5b4YdaMb+MeRjoA==", "66d91a80-61bc-4fe4-a70d-c55771c3ea58" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000007-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "7c09bab4-a6fe-4a3e-8ac5-1bf5e7d3b6aa", "AQAAAAIAAYagAAAAEAsQcQ1O5I8o6b6Vcp0u5suJGUfLojkxoAeJbiCRkmKLht5YMSGtyRPzQjAnWgkgKg==", "ddffcd9e-2971-4299-b921-7652a733b41b" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000008-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "cb61f07a-4a6a-4a4d-9600-56adf55a2c59", "AQAAAAIAAYagAAAAEJL9DiA2bxt3JivyMpnms1O0jmgSjVTo08oYL25H9BU4EtXQbigrtkqxzoYLoTiypg==", "5adc21ae-1231-4a75-a908-fef99914bd7b" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000009-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "c118c7a4-58ff-49ae-81cd-fbae6258e01b", "AQAAAAIAAYagAAAAEAEHHW+itxOqr7w33E4+ubx+M46BtfimcCsqHFM7kyjU6+HbYlrICWaoIVSHzcr23g==", "a3d745a7-5195-4004-93bf-527ad1db4107" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "0000000a-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "ecc6f406-1d07-4928-8d81-b6735d12b2ee", "AQAAAAIAAYagAAAAENASp1abcd31cJebeoQjvW8f93eC3xJ9Wdjh10CwFeIvFIAlPBNd0s05FeKFUZTe5w==", "05170589-d80e-471f-b90c-b09af9265e72" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "0000000b-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "b1440f4e-59bc-4b23-a110-a20ec2f54b90", "AQAAAAIAAYagAAAAEOLmy7wP7S/Yu+SJFpgiXHmV4HI7c6cR9W2JCOsUAeOyzNeu2JQTUxYOt0tjUo9X/Q==", "d2c139c7-a084-4209-ae4e-6b0a293bc44e" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000003-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "7521b93c-db34-4a69-93b2-aba8b719ae1c", "AQAAAAIAAYagAAAAENpIxTjTjJQtkBRnWtE5H/NND+YY8BEZBVU/dU5sekgsVGMp7zWNYYzCUzC33um3GA==", "3b4cc424-4a3d-4042-9734-2dcf56f83a9d" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000004-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "b214ddb3-199b-4d63-a58f-3f538c207489", "AQAAAAIAAYagAAAAEF5OzyzVn26z+XBBXMb+IzYwvYDuKkRvJmk5Kb8zrJvUx1fY3oXH2S6bmyoZNkAs6g==", "b7fdc6c8-243a-46cd-8f78-409b65a9abc6" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000005-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "4f06eba1-0128-4444-835a-4e652b438220", "AQAAAAIAAYagAAAAEOnv8xLpJc10FnE1th/69OSOqZ8gSEe3gCedPHzjPrkYv7xBePPZhCQrx05o1Nx1zQ==", "7de819da-b6fd-4d4a-ada3-77b3538dacae" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000006-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "28da74d1-1710-4e6b-86fa-45c5915dfd98", "AQAAAAIAAYagAAAAEL06s85gaj/YETabGixY8D3cOQQZCzFhC3Xi/CvhwNcQe0S3LDomj6Zed5AwKBdt0g==", "4f344595-c0f6-4da3-ac27-cd0b6e20a6d9" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000007-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "40f7962b-18e6-43f8-b7d5-7679a83214b3", "AQAAAAIAAYagAAAAEBpE5RwUiy36pqsYjLot1feDGsfNXGWXkLFRPG0Eu9nn3ojcDzLuTc+/hKOJTljOFQ==", "a0f209e6-a637-4f46-a2ff-1016639bb774" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000008-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "d2378285-72c8-43d6-aff9-3aaebfb86390", "AQAAAAIAAYagAAAAEJHOCH1Nvz+24xgBgQPbY2PA8BxtR2/r8a16sJtWz1JrZvjmgAW1HC4JlErAL2NjgA==", "6267c477-11af-4406-96ea-4a68271a6d80" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "00000009-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "d34cec38-a03c-449c-9d4a-24f284cce883", "AQAAAAIAAYagAAAAELEdAp490K5YLhmHNulgsFRK/NqhDs1aN7U0XlwC7dwXZfV47Cl5zwiwgrUy8XdaWg==", "fb873cdd-8742-4cc7-a6c8-fc5645de772e" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "0000000a-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "9dec212e-0c6c-474a-98bd-c0042c1e9a2b", "AQAAAAIAAYagAAAAEHFJTYluQjWKLHtvFydAc6LPR8Ylq50Wi3H8wNMns3yVK6NQmpwAkV+FetWeizgVUw==", "f483fc89-96b0-4617-8fb2-1e48e2b8d57b" });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "0000000b-0000-0000-0000-000000000000",
                columns: new[] { "ConcurrencyStamp", "PasswordHash", "SecurityStamp" },
                values: new object[] { "9f49a3d6-9e5e-4833-a2c1-bf7b2bc841b8", "AQAAAAIAAYagAAAAEFsdIimOtPWkem+hgvlekFfzvlhFxjx5FkDnTU17KP2BObVNsKt5NvrUM4tLzOAs1Q==", "687bc5bf-d19b-449b-aeaa-4034c3ed9d27" });
        }
    }
}
