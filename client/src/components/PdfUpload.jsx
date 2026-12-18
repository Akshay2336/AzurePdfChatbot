
import { FileText, CheckCircle2 } from "lucide-react";

export default function PdfUpload() {
  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <div className="mb-4">
        <h2 className="text-sm font-semibold text-slate-900">
          Knowledge Base
        </h2>
        <p className="mt-1 text-xs text-slate-500">
          Preloaded document available for questions
        </p>
      </div>

      <div className="flex items-center gap-3 rounded-xl bg-slate-50 p-3">
        <div className="grid h-10 w-10 place-items-center rounded-lg bg-red-50 text-red-600">
          <FileText size={20} />
        </div>

        <div className="min-w-0 flex-1">
          <p className="truncate text-sm font-medium text-slate-900">
            B-READY-MH-2026 (1).pdf
          </p>

          <p className="mt-1 text-xs text-slate-500">
            Pre-indexed PDF document
          </p>
        </div>

        <CheckCircle2 size={20} className="text-green-600" />
      </div>

      <p className="mt-3 text-xs text-slate-500">
        You can ask questions about this document using the chatbot.
      </p>
    </section>
  );
}
