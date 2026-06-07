# QuickBite Real-Time Delivery Processing System

A cloud-based food delivery order processing system built on Microsoft Azure.
Designed as a practicum demonstration of real-time order ingestion, validation,
storage, and monitoring using Azure Functions, Azure SQL Database, and ASP.NET Core MVC.

---

## What the System Does

QuickBite simulates the backend of a busy food delivery platform. During peak periods
such as lunch, dinner, weekends, and promotional campaigns, large volumes of orders flow
into the system. The application receives those orders, validates them, stores them in a
relational database, and presents live results on a management dashboard.

The system proves end-to-end order processing without any complex infrastructure:
a web form or bulk simulator sends an order as JSON, an Azure Function receives and
validates it, the database stores the result, and the dashboard reflects it immediately.

---

## Technology Stack

| Layer | Technology |
|---|---|
| Web Application | ASP.NET Core MVC (.NET 10) |
| Order Ingestion | Azure Functions HTTP Trigger (Isolated Worker, .NET 10) |
| Database | Azure SQL Database |
| Frontend Styling | Bootstrap 5 |
| Data Access | Microsoft.Data.SqlClient (ADO.NET) |
| Hosting Region | South Africa North |

---

## Projects

### FoodDeliveySystem.Web
The ASP.NET Core MVC web application. Provides six pages accessible from the
navigation bar: Dashboard, Submit Order, Processed Orders, Restaurant Analytics,
Error Logs, and the Order Simulator.

### FoodDeliverySystens.Function
The Azure Functions isolated worker project. Contains a single HTTP Trigger function
named `IngestOrder` that acts as the entry point for all order data. The function
validates incoming JSON, writes valid orders to the database, and logs invalid orders
to the error table.

---

## System Flow

```
User (form or simulator)
        |
        | HTTP POST  (JSON order payload)
        v
ASP.NET Core Web App
        |
        | HTTP POST  (forwards JSON to Azure Function)
        v
Azure Function  --  IngestOrder HTTP Trigger
        |
        |-- Validates all required fields and order amount
        |
        |-- Valid order  -->  INSERT into Orders table
        |                -->  INSERT into ProcessedOrders table
        |                -->  MERGE into OrderAnalytics table
        |
        |-- Invalid order  -->  INSERT into ErrorLogs table
        |
        | Returns JSON response  { success, orderId, orderStatus }
        v
Web App displays result to user

Dashboard reads live data from Azure SQL and shows summary cards + recent orders
```

---

## Pages

### Dashboard
The home page. Displays five live summary cards pulled directly from Azure SQL:

- Total Orders processed
- Total Revenue generated
- Failed Orders logged in Error Logs
- Average Order Value
- Most Popular Restaurant

Below the cards is a table of the 10 most recent orders.

### Submit Order
A manual order entry form. The user fills in customer name, restaurant, food items,
order amount, delivery address, and payment status. On submission the web app sends
the order as a JSON POST to the Azure Function and displays the success or failure
response inline on the page.

### Processed Orders
A full scrollable table of every order stored in the `Orders` table, sorted newest
first. Columns include Order ID, Customer, Restaurant, Food Items, Amount, Address,
Order Status, Driver Status, Payment Status, and Time.

### Restaurant Analytics
Shows aggregated order and revenue data grouped by restaurant. Each row includes
total orders, total revenue, average order value, and a visual revenue share
progress bar so the most popular restaurants are immediately obvious.

### Error Logs
Displays every order that failed validation, showing the Error ID, Order ID (if
available), the specific validation error message, and the timestamp. Used to prove
that invalid or malformed orders are caught and recorded rather than silently dropped.

### Simulator
The load testing and demonstration page. Four buttons send bulk orders directly to
the Azure Function:

- Send 100 Orders
- Send 500 Orders
- Send 1000 Orders
- Send Invalid Orders

The simulator generates realistic random data: customer names, restaurant names,
food items, Johannesburg delivery addresses, and order amounts between R50 and R500.
Orders are sent concurrently (20 at a time) for speed. After the run completes, the
results panel shows orders sent, successful count, failed count, start time, end time,
and total duration in seconds.

The Invalid Orders button deliberately sends five orders with missing required fields
and zero amounts to prove that the Azure Function catches and logs bad data.

---

## Database Tables

| Table | Purpose |
|---|---|
| Orders | Every successfully validated order |
| ProcessedOrders | Processing confirmation record per order |
| OrderAnalytics | Running totals per restaurant, updated on each order |
| ErrorLogs | Every order that failed validation, with the error reason |

---

## Azure Function: IngestOrder

**Endpoint:** `POST /api/IngestOrder`

**Accepts:** JSON body

```json
{
  "orderId": "ORD20260606123000",
  "customerName": "John Smith",
  "restaurantName": "QuickBite Pizza",
  "foodItems": "Pizza, Coke",
  "orderAmount": 185.50,
  "deliveryAddress": "Rosebank, Johannesburg",
  "orderTime": "2026-06-06T12:30:00",
  "paymentStatus": "Paid"
}
```

**Validation rules enforced by the function:**

- OrderID is required
- CustomerName is required
- RestaurantName is required
- FoodItems is required
- OrderAmount must be greater than 0
- DeliveryAddress is required
- PaymentStatus is required

**Default values set by the function:**

- OrderStatus is always set to `Received`
- DriverStatus is always set to `Pending Assignment`

**Returns:**

```json
{ "success": true, "message": "Order processed successfully", "orderId": "ORD...", "orderStatus": "Received" }
```

---

## Configuration

### Web App (appsettings.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "<azure-sql-connection-string>"
  },
  "FunctionSettings": {
    "IngestOrderUrl": "https://<your-function-app>.azurewebsites.net/api/IngestOrder"
  }
}
```

### Azure Function (local.settings.json — local development only)

```json
{
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "SqlConnectionString": "<azure-sql-connection-string>"
  }
}
```

When deployed to Azure, add `SqlConnectionString` as an Application Setting in the
Function App configuration blade in the Azure Portal.

---

## Database Setup

Run `database/CreateTables.sql` against your Azure SQL Database once before
starting the application. The script creates all four tables and four indexes.

You can run it using SQL Server Management Studio, Azure Data Studio, or the
Azure Portal Query Editor.

---

## Running Locally

Start the Azure Function:
```
cd FoodDeliverySystens.Function
func start
```

Start the web application:
```
cd FoodDeliveySystem.Web
dotnet run
```

Open `https://localhost:7137` in a browser. Both must be running at the same time.

---

## Demonstrating the System

**Step 1 - Single order:** Open Submit Order, fill in all fields, click Submit Order.
Go to Dashboard and Processed Orders to confirm the order was stored.

**Step 2 - Bulk load:** Open Simulator, click Send 100 Orders. Watch the results
panel count successes and duration. Refresh Dashboard to see updated totals.

**Step 3 - Scale test:** Click Send 500 Orders, then Send 1000 Orders. Observe that
the system handles concurrent load and all orders appear in Processed Orders.

**Step 4 - Error handling:** Click Send Invalid Orders. Five deliberately broken
orders are sent. Check Error Logs to confirm all five failures were captured with
their specific validation error messages.

**Step 5 - Analytics:** Open Restaurant Analytics to see revenue and order
distribution across the five restaurants after the bulk runs.

---

## Why HTTP Trigger Instead of Event Hubs

Azure Event Hubs is a high-throughput streaming service designed for millions of
events per day with asynchronous consumer groups and partition processing. It adds
significant setup complexity (namespace, hub, consumer group, checkpoint storage)
and returns no immediate feedback to the caller.

The Azure Function HTTP Trigger provides the same order ingestion capability for
this demonstration with far less configuration. The caller receives an immediate
JSON response confirming success or failure, which is essential for the simulator
results display and the manual order form feedback.

Architecturally the two are interchangeable at the function level. To move to
Event Hubs in production, only the trigger attribute in `IngestOrder.cs` changes
from `[HttpTrigger]` to `[EventHubTrigger]`. All business logic remains identical.

---

## Autoscaling in Production

**Azure Functions (Consumption Plan)**
Scales automatically from zero to hundreds of instances based on incoming HTTP
request volume. No configuration is needed. The platform adds instances when
the pending request queue grows and removes them when traffic drops.

**App Service (Web Application)**
In the Azure Portal, navigate to the App Service Plan and open Scale Out.
Add a scale-out rule triggered when average CPU exceeds 70 percent for five
minutes, increasing the instance count by one. Add a scale-in rule when CPU
drops below 30 percent for ten minutes. Set a maximum of five to ten instances.

**Azure SQL Database**
Enable the Serverless compute tier to pause the database automatically during
inactivity and scale vCores up or down based on query load. Alternatively,
upgrade to a higher DTU or vCore tier during scheduled high-traffic campaigns
such as promotions or weekend peaks.
