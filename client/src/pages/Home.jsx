
import { useState } from "react";
import ChatInput from "../components/ChatInput";
import ChatWindow from "../components/ChatWindow";
import PdfUpload from "../components/PdfUpload";
import { askQuestion } from "../services/api";
function getErrorMessage(error) {
  return (
    error.response?.data?.detail ||
    error.response?.data?.title ||
    error.message ||
    "An unexpected error occurred."
  );
}

export default function Home() {
  // Store the conversation messages.
  const [messages, setMessages] = useState([]);

  // Track whether the chatbot is generating an answer.
  const [isLoading, setIsLoading] = useState(false);

  // Send a question to the Azure .NET backend.
  async function handleSend(question) {
    // Add the user's question to the chat.
    setMessages((current) => [
      ...current,
      {
        id: crypto.randomUUID(),
        role: "user",
        content: question,
      },
    ]);

    setIsLoading(true);

    try {
      // Ask the Azure PDF chatbot.
      const response = await askQuestion(question);

      // Add the chatbot's answer.
      setMessages((current) => [
        ...current,
        {
          id: crypto.randomUUID(),
          role: "assistant",
          content: response.answer,
        },
      ]);
    } catch (error) {
      // Display an error if the API request fails.
      setMessages((current) => [
        ...current,
        {
          id: crypto.randomUUID(),
          role: "assistant",
          content: `I couldn't answer that: ${getErrorMessage(error)}`,
        },
      ]);
    } finally {
      setIsLoading(false);
    }
  }

  return (
    <main className="min-h-screen bg-slate-100 px-4 py-6 md:px-6 md:py-8">
      <div className="mx-auto max-w-6xl">

        {/* Application heading */}
        <header className="mb-6">
          <h1 className="text-2xl font-bold tracking-tight text-slate-900">
            PDF AI ASSISTANT
          </h1>

          <p className="mt-1 text-sm text-slate-500">
            Ask questions about the B-READY Methodology Handbook.
          </p>
        </header>

        <div className="grid gap-5 lg:grid-cols-[320px_minmax(0,1fr)]">

          {/* Display the preloaded PDF information */}
          <PdfUpload />

          {/* Chat interface */}
          <section className="flex h-[calc(100vh-150px)] min-h-[520px] flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">

            <div className="border-b border-slate-200 px-5 py-4">
              <h2 className="text-sm font-semibold text-slate-900">
                Chat
              </h2>
            </div>

            <ChatWindow
              messages={messages}
              isLoading={isLoading}
            />

            <ChatInput
              disabled={isLoading}
              onSend={handleSend}
            />

          </section>
        </div>
      </div>
    </main>
  );
}
