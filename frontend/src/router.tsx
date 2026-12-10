import { createBrowserRouter } from 'react-router'
import { Layout } from './components/Layout'
import { AdminPage } from './pages/AdminPage'
import { AttemptPage } from './pages/AttemptPage'
import { ExamDetailPage } from './pages/ExamDetailPage'
import { ExamListPage } from './pages/ExamListPage'
import { FlashcardListPage } from './pages/FlashcardListPage'
import { FlashcardReviewPage } from './pages/FlashcardReviewPage'
import { HomePage } from './pages/HomePage'
import { MistakesPage } from './pages/MistakesPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { PracticePage } from './pages/PracticePage'
import { SentenceSetPage } from './pages/SentenceSetPage'
import { SentencesPage } from './pages/SentencesPage'
import { WordsPage } from './pages/WordsPage'
import { ResultPage } from './pages/ResultPage'

export const router = createBrowserRouter([
  {
    Component: Layout,
    children: [
      { index: true, Component: HomePage },
      { path: 'exams', Component: ExamListPage },
      { path: 'exams/:id', Component: ExamDetailPage },
      { path: 'attempts/:id', Component: AttemptPage },
      { path: 'attempts/:id/result', Component: ResultPage },
      { path: 'attempts/:id/mistakes', Component: MistakesPage },
      { path: 'practice', Component: PracticePage },
      { path: 'words', Component: WordsPage },
      { path: 'sentences', Component: SentencesPage },
      { path: 'sentences/:id', Component: SentenceSetPage },
      { path: 'flashcards', Component: FlashcardListPage },
      { path: 'flashcards/review', Component: FlashcardReviewPage },
      { path: 'admin', Component: AdminPage },
      { path: '*', Component: NotFoundPage },
    ],
  },
])
