Prerequisites
The following software is required to build and run the Weather API locally:
•	Windows 10 or Windows 11 (64-bit)
•	.NET 10 SDK
•	Git (for cloning the repository)
•	Internet connection (for downloading the source code and restoring NuGet dependencies)
•	A valid weather service API key
1. Install .NET 10 SDK
Download and install the .NET 10 SDK from the official Microsoft website:
https://dotnet.microsoft.com/download/dotnet/10.0
Select the SDK installer for Windows x64.
After installation, open PowerShell or Windows Terminal and verify the installation:
dotnet --version
The installed SDK version should be 10.0.xxx.
2. Install Git
Download and install Git for Windows:
https://git-scm.com/downloads/win
Use the default installation options unless you have a specific preference.
3. Download the source code
Open PowerShell or Windows Terminal and execute:
git clone https://github.com/petukhovn/weatherapi.git
Navigate to the application folder:
cd weatherapi\WeatherApi
Alternatively, download the source as a ZIP file from GitHub and extract it to your local PC:
https://github.com/petukhovn/weatherapi/tree/main/WeatherApi
4. Restore dependencies
In Windows PowerShell from the Weather API project directory, execute:
dotnet restore
This downloads the required NuGet packages.
5. Build the application
Compile the application using:
dotnet build
A successful build should complete without errors.
6. Configure the API key
From the application project directory, initialize User Secrets if they have not already been initialized:
dotnet user-secrets init
Set the API key using the configuration key expected by the application. Use the command below replacing YOUR_API_KEY with your actual API key.
dotnet user-secrets set "ApiKey" "YOUR_API_KEY"
7. Run the Weather API
Start the application:
dotnet run
The console will display the local address(es) on which the API is listening, for example:
Now listening on: http://localhost:5058
The actual port number depends on the local application configuration.
8. Test the API
Prepare the measurements.jsonl file with weather measurements and run the following command in Win powershell:
curl.exe -X POST "http://localhost:5058/api/weather/aggregatemeasurements" `
  -H "X-API-Key:  YOUR_API_KEY" `
  -H "Content-Type: application/x-ndjson" `
  --data-binary "@measurements.jsonl"

Troubleshooting
•	dotnet command not found: Ensure the .NET 10 SDK is installed and restart your terminal.
•	Build errors: Verify the installed SDK version and run dotnet restore again.
•	API key/authentication errors: Verify that the API key is valid and configured using the correct application setting.
•	Port already in use: Stop the other process using the port or use another configured port in the launchSettings.json file.

9. Build the test client
In a new Windows PowerShell window go to the weatherapi\WeatherApi.TestClient directory. Restore dependencies and build the test client using:
dotnet restore
dotnet build
10. Configure the API key for the test client
In the PowerShell window add the application API key to the test client environment replacing YOUR_API_KEY with your actual API key:
$env:ApiKey = "YOUR_API_KEY"
11. Start the test client
Run the following command:
dotnet run
The test client reads the required configuration values from the appsettings.json file, generates test data, and sends it to the Weather Aggregation Service.
Once the application has processed the request, the test client receives the response and prints the returned results.
An optional command-line argument allows you to specify the number of measurements to generate, overriding the value configured in the configuration file.
For example, to generate 2,000,000 measurements, run:
dotnet run – 2000000
If you have configured the Weather Aggregation Service to use a different port, you must update the port number in the test client's Endpoint setting in appsettings.json to match.
12. Sample input and output
Sample input:
{"stationName":"Tokyo","temperature":-44.7}
{"stationName":"Tokyo","temperature":-82.2}
{"stationName":"Hamburg","temperature":-51.2}
{"stationName":"Cairo","temperature":-39.7}
{"stationName":"Dublin","temperature":26}
{"stationName":"New York","temperature":-82}
{"stationName":"Hamburg","temperature":14.4}
{"stationName":"Dublin","temperature":27.1}
{"stationName":"Tokyo","temperature":15.3}
{"stationName":"Hamburg","temperature":43.7}
{"stationName":"Cairo","temperature":-16.5}
{"stationName":"Sydney","temperature":-81.4}
{"stationName":"Hamburg","temperature":14.1}
{"stationName":"Dublin","temperature":39.5}
{"stationName":"New York","temperature":53.1}
{"stationName":"Prague","temperature":6.1}
{"stationName":"Hamburg","temperature":66.1}
{"stationName":"Hamburg","temperature":93.9}
{"stationName":"Cairo","temperature":98.7}
{"stationName":"Dublin","temperature":30.1}

Sample output:
{"stationName":"Cairo","min":-39.7,"mean":14.2,"max":98.7}
{"stationName":"Dublin","min":26.0,"mean":30.7,"max":39.5}
{"stationName":"Hamburg","min":-51.2,"mean":30.2,"max":93.9}
{"stationName":"New York","min":-82.0,"mean":-14.5,"max":53.1}
{"stationName":"Prague","min":6.1,"mean":6.1,"max":6.1}
{"stationName":"Sydney","min":-81.4,"mean":-81.4,"max":-81.4}
{"stationName":"Tokyo","min":-82.2,"mean":-37.2,"max":15.3}

DESIGN DECISIONS FOR THE WEATHER AGGREGATION SERVICE
The key design goal was to handle very large input files efficiently while keeping the code maintainable, testable, and secure.

1. Architecture and separation of concerns
The application was separated into distinct responsibilities instead of putting all logic inside the controller.
ApiKeyMiddleware - Authenticate incoming requests
WeatherApiController - Read request stream and manage HTTP response
MeasurementLineProcessor - Parse, validate, normalize, aggregate
StationEntry - Store the station name and the aggregated data
StationAccumulator - Maintain min, max, sum, count per station
EntryProcessor - Serialize each station's result into JSONL

The reasons for this architecture:
- Single responsibility: each class has a specific job.
- Testability: classes such as MeasurementLineProcessor and EntryProcessor can be tested independently without starting a web server.
- Maintainability: validation, aggregation, HTTP handling and output formatting can be changed independently.
- Dependency injection: the controller depends on interfaces, allowing fake implementations in controller tests.
The controller acts as the orchestration layer rather than being responsible for the business logic.

2. Streaming input instead of loading the entire file into memory.
Decision: Process the input incrementally, one measurement at a time.
This keeps memory usage low, regardless of the input file size. The service can handle files much larger than the available RAM because it only stores the aggregated results, not every individual measurement. As a result, a 1 GB file and a 10 GB file follow the same processing approach.
The trade-off is that processing is sequential. The input cannot be randomly accessed or reprocessed without reading the stream again.

3. Aggregation using a dictionary.
Decision: Use a dictionary to look up and maintain station aggregates.
A dictionary provides average O(1) lookup, which is efficient when processing millions of records.
Using OrdinalIgnoreCase to compare station names because station names should be treated as equal regardless of casing.

4. Aggregation instead of storing raw measurements.
Decision: Store only the information needed to calculate the result. For every station I store a running summary.
Memory consumption is proportional to the number of unique stations, rather than the number of measurements.

5. Decimal instead of floating-point temperatures.
Decision: Use decimal for temperatures and calculations.
This helps with avoiding floating-point rounding errors.

6. Streaming the response
Decision: Write the response incrementally instead of building a complete response string.
Use the response body stream to write the station entries as they are serialized.
Streaming avoids creating an unnecessary complete serialized response in memory.

7. Secure configuration.
I moved the API key from appsettings.json to .NET User Secrets to keep API secrets out of source control.
In production, the Azure Key Vault can be used for storing and accessing the ApiKey.
Also, there is a less secure opion to configure the API key as a secret in the hosting platform by an authorised administrator.

8. Dependency injection and interfaces
Use interfaces and dependency injection where they improve testability and separation.

9. Error handling strategy
Decision: Reject invalid measurements and fail fast if required configuration is missing.
As the requirements didn't specify how invalid measurement lines should be handled, I decided to reject the request as soon as the first invalid measurement is encountered.
For a real-world service, a more tolerant approach might be appropriate, such as allowing a limited number or percentage of invalid measurements before rejecting the request. This would depend on the business requirements and how critical data quality is.


PERFORMANCE CONSIDERATIONS
- Streaming: Input and output are processed line by line, avoiding loading the entire dataset into memory.
- Memory efficiency: Only min, max, sum, and count are stored per station, rather than individual measurements.
- Efficient lookups: A dictionary provides O(1) average lookup time for station aggregation.
- Minimal allocations: Measurement objects are short-lived and discarded after processing.
- Buffering: A 64 KB StreamReader buffer reduces underlying read operations.
- Asynchronous I/O: Reading and writing asynchronously improves resource utilization under concurrent requests.
- Cancellation: Request cancellation stops unnecessary processing if the client disconnects.
Overall, processing is O(N) time with O(S) memory, where N is the number of measurements and S is the number of unique stations.

ASSUMPTIONS
- The request size can exceed 10 GB, with up to 1 billion measurements.
- The number of stations is expected to be much smaller than the number of measurements, so memory consumption should remain relatively low.
- Persistent logging is not required by the specification, so no persistent logs are maintained.
- The error-handling requirements are not specified, so the request is rejected as soon as the first invalid measurement is encountered.
- Data storage requirements are not specified, so measurements are aggregated in memory and not stored persistently.
- The API key is supplied through secure configuration (User Secrets locally and a deployment secret in production).
- The service runs in an ASP.NET Core hosting environment with sufficient resources for concurrent requests.
- The network connection is expected to be sufficiently reliable to support large uploads.
