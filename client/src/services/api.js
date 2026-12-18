
import axios from "axios";

// Connect to the new ASP.NET Core Web API.
const api = axios.create({
  // Use the same domain in production.
  // Use the local .NET API during development.
  baseURL: import.meta.env.PROD
    ? ""
    : "http://localhost:5193",

  timeout: 300000,
});
// PDF uploads are no longer supported.
// The PDF is already stored and indexed in Azure.
export async function uploadPdf() {
  throw new Error(
    "PDF uploads are disabled. The chatbot uses the pre-indexed PDF."
  );
}

// Send the user's question to the Azure chatbot API.
export async function askQuestion(documentIdOrQuestion, maybeQuestion) {
  // Support both the old two-argument call and the new one-argument call.
  const question = maybeQuestion ?? documentIdOrQuestion;

  const response = await api.post("/api/chat/ask", {
    question: question,
  });

  return response.data;
}

export default api;
