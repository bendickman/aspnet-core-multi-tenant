using MultiTenant.Api.Controllers.Requests;
using MultiTenant.Core.DTOs;
using NUnit.Framework;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;

namespace MultiTenant.IntegrationTests.ControllerTests
{
    public class ProductControllerTests : ApiIntegrationTest
    {
        private IDictionary<string, string> _headers = new Dictionary<string, string>
        {
            { "tenant", "TestTenant" },
        };

        private string _requestUrl = $"{BaseUri}v1/product";

        [Test]
        public async Task Post_SuccessfullySavesNewProduct()
        {
            var productRequest = new CreateProductRequest
            {
                Name = "Test Product 1",
                Description = "Test Product 1 Description",
                Rate = 1,
            };

            var response = await RequestSender
                .Post(_requestUrl, productRequest, headers: _headers);

            var createdProduct = await ApiResponse.GetResponse<Product>(response);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(createdProduct.Name, Is.EqualTo(productRequest.Name));
            Assert.That(createdProduct.Description, Is.EqualTo(productRequest.Description));
            Assert.That(createdProduct.Rate, Is.EqualTo(productRequest.Rate));
        }
    }
}
