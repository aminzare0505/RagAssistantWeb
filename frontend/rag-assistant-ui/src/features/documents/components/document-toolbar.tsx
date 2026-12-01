import { Search } from 'lucide-react';
import { useId } from 'react';

import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { useLanguage } from '@/i18n/use-language';

import { formatNumber } from '../lib/format';
import { DOCUMENT_PAGE_SIZES, type DocumentQuery } from '../lib/query';

interface DocumentToolbarProps {
  query: DocumentQuery;
  total: number;
  onSearchChange: (value: string) => void;
  onPageSizeChange: (value: number) => void;
}

export function DocumentToolbar({
  query,
  total,
  onSearchChange,
  onPageSizeChange,
}: DocumentToolbarProps) {
  const { t, language } = useLanguage();
  const searchId = useId();
  const pageSizeId = useId();

  return (
    <div className="flex flex-col gap-3 p-4">
      <div className="relative">
        <label htmlFor={searchId} className="sr-only">
          {t.documents.searchLabel}
        </label>
        <Search
          aria-hidden
          className="pointer-events-none absolute start-2.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
        />
        <Input
          id={searchId}
          type="search"
          value={query.q}
          onChange={(event) => onSearchChange(event.target.value)}
          placeholder={t.documents.searchPlaceholder}
          className="ps-8"
        />
      </div>

      <div className="flex flex-wrap items-end justify-between gap-3">
        <div className="space-y-1">
          <label htmlFor={pageSizeId} className="text-xs font-medium text-muted-foreground">
            {t.documents.pageSizeLabel}
          </label>
          <Select
            id={pageSizeId}
            value={String(query.size)}
            onChange={(event) => onPageSizeChange(Number(event.target.value))}
          >
            {DOCUMENT_PAGE_SIZES.map((size) => (
              <option key={size} value={size}>
                {formatNumber(size, language)}
              </option>
            ))}
          </Select>
        </div>

        <p className="text-xs text-muted-foreground" aria-live="polite">
          {t.documents.resultCount(formatNumber(total, language))}
        </p>
      </div>
    </div>
  );
}
