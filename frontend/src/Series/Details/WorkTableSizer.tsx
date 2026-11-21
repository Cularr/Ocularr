import { uniqBy } from 'lodash';
import React, {
  memo,
  MutableRefObject,
  ReactNode,
  useContext,
  useMemo,
} from 'react';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import Column from 'Components/Table/Column';
import VirtualTableRow from 'Components/Table/VirtualTableRow';
import { useSingleSeries } from 'Series/useSeries';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import ChapterTitleLink from 'Work/ChapterTitleLink';
import formatWorkNumber from 'Work/formatWorkNumber';
import getChapterLabel from 'Work/getChapterLabel';
import getWorkStatus from 'Work/getWorkStatus';
import getWorkTitleFallback from 'Work/getWorkTitleFallback';
import LinkedSeriesTitle from 'Work/LinkedSeriesTitle';
import Work from 'Work/Work';
import { WorkFile } from 'WorkFile/WorkFile';
import { WorkFileContext } from 'WorkFile/WorkFileProvider';
import WorkRow from './WorkRow';
import WorkRowGroup from './WorkRowGroup';
import styles from './SeriesDetailsVolume.module.css';
import rowStyles from './WorkRow.module.css';
import groupingStyles from './WorkRowGrouping.module.css';

type Get<T = unknown> = (
  work: Work,
  file: WorkFile | undefined,
  files: WorkFile[]
) => T;
type GetText = Get<string | undefined>;

const NO_CHILD_WORKS: Work[] = [];

const LINES: Record<string, GetText> = {
  path: (_, file) => file?.path,
  relativePath: (_, file) => file?.relativePath,
  releaseGroup: (_, file) => file?.releaseGroup,
  size: (_, file) => (file?.size ? formatBytes(file.size) : undefined),
  pageCount: (_, file) => String(file?.mediaInfo?.pageCount || ''),
  readingDirection: (_, file) => file?.mediaInfo?.readingDirection,
  image: (_, file) => {
    const { imageFormat, imageWidth, imageHeight } = file?.mediaInfo ?? {};
    const size =
      imageWidth && imageHeight ? `${imageWidth}×${imageHeight}` : '';

    return `${imageFormat ?? ''}${imageFormat && size ? ' - ' : ''}${size}`;
  },
};

const SAMPLES: Record<string, Get> = {
  languages: (_work, _file, files) => {
    const languages = uniqBy(
      files.flatMap((file) => file.languages),
      'id'
    );

    return languages.length > 1 || languages[0]?.name;
  },
  customFormats: (_, file) => file?.customFormats.map(({ name }) => name),
  customFormatScore: (_, file) =>
    formatCustomFormatScore(
      file?.customFormatScore ?? 0,
      file?.customFormats.length ?? 0
    ),
  indexerFlags: (_, file) => !!file?.indexerFlags,
};

function hasBreak(value?: string) {
  return !!value && /[\n\r\f]/.test(value);
}

function toLines(values: (string | undefined)[]) {
  return [...new Set(values.filter((v): v is string => !!v && !hasBreak(v)))]
    .sort((a, b) => b.length - a.length)
    .join('\n');
}

interface WorkTableSizerProps {
  seriesId: number;
  columns: Column[];
  works: Work[];
  childWorksByParentId: Map<number, Work[]>;
  expandedWorkIds: Set<number>;
  lastToggledChildWorks: MutableRefObject<Map<number, number>>;
  onExpandPress: (workId: number) => void;
  onMonitorWorkPress: (
    workId: number,
    value: boolean,
    { shiftKey }: { shiftKey: boolean }
  ) => void;
}

function WorkTableSizer({
  seriesId,
  columns,
  works,
  childWorksByParentId,
  expandedWorkIds,
  lastToggledChildWorks,
  onExpandPress,
  onMonitorWorkPress,
}: WorkTableSizerProps) {
  const {
    title: seriesTitle,
    chapterTerm,
    monitored: seriesMonitored,
    ordering,
    seriesType,
  } = useSingleSeries(seriesId)!;
  const workFiles = useContext(WorkFileContext);
  const { showRelativeDates, shortDateFormat, timeFormat } =
    useUiSettingsValues();
  const { visible, childIds, cells, samples, lineRows } = useMemo(() => {
    const filesById = new Map(workFiles?.map((file) => [file.id, file]));
    const visible = columns.filter((c) => c.isVisible).map((c) => c.name);
    const childIds = new Set<number>();
    const rows = new Map<number, Work>();

    works.forEach((work) => rows.set(work.id, work));
    expandedWorkIds.forEach((workId) =>
      childWorksByParentId.get(workId)?.forEach((child) => {
        if (!rows.has(child.id)) {
          rows.set(child.id, child);
          childIds.add(child.id);
        }
      })
    );

    const candidates = [...rows.values()].map((work) => {
      const files = work.workFileIds.flatMap((id) => filesById.get(id) ?? []);

      return { work, file: filesById.get(work.workFileIds[0]), files };
    });
    const cells: Record<string, ReactNode[]> = {};
    const samples = new Map<Work, string[]>();

    const addSample = (work: Work, name: string) =>
      samples.set(work, [...(samples.get(work) ?? []), name]);

    const lines: Record<string, GetText> = {
      ...LINES,
      releaseDateUtc: ({ releaseDateUtc }) =>
        releaseDateUtc &&
        getRelativeDate({
          date: releaseDateUtc,
          shortDateFormat,
          showRelativeDates,
          timeFormat,
          timeForToday: true,
        }),
    };

    const keys: Record<string, Get> = {
      ...SAMPLES,
      number: (work) => [
        work.kind,
        (work.kind === 'volume'
          ? formatWorkNumber(work, true)
          : getChapterLabel(work)
        ).replace(/\d/g, '0'),
        ordering === 'sequential' &&
          work.kind === 'chapter' &&
          !work.absoluteNumber,
        !childIds.has(work.id) && childWorksByParentId.has(work.id),
        childIds.has(work.id),
      ],
      actions: (work) => [
        !visible.includes('number') &&
          !childIds.has(work.id) &&
          childWorksByParentId.has(work.id),
      ],
      status: (work, _, files) => {
        if (work.grabbed) {
          return 'grabbed';
        }

        const status = getWorkStatus(work, false, seriesMonitored);
        const file = files.find((f) => f.qualityCutoffNotMet) ?? files[0];

        if (status === 'partial') {
          return work.id;
        }

        return status === 'downloaded' && file
          ? [file.quality, file.qualityCutoffNotMet]
          : status;
      },
    };

    if (visible.includes('title')) {
      const titles = candidates.map(({ work }) => {
        const { linkedSeries = [] } = work;
        const linked =
          seriesType === 'magazine' && linkedSeries.length
            ? linkedSeries
            : undefined;

        return {
          work,
          linked,
          linkedTitles: linked?.map((s) => s.title).join(', '),
          text:
            work.title ||
            getWorkTitleFallback(work, chapterTerm, seriesTitle) ||
            undefined,
        };
      });

      titles
        .filter(
          ({ text, linkedTitles }) => hasBreak(text) || hasBreak(linkedTitles)
        )
        .forEach(({ work }) => addSample(work, 'title'));

      cells.title = Object.values(
        Object.groupBy(titles, ({ linked }) => (linked ? 'linked' : 'plain'))
      ).map((group = []) => {
        const [{ work, linked }] = group;
        const titleText = toLines(group.map(({ text }) => text));
        const linkedText = toLines(group.map((title) => title.linkedTitles));

        const titleLink = (
          <ChapterTitleLink
            workId={work.id}
            seriesId={seriesId}
            chapterTitle={titleText}
            workEntity="works"
          />
        );

        return (
          <VirtualTableRowCell key="title" className={rowStyles.nowrap}>
            <div className={rowStyles.sizerLines}>
              {linked ? (
                <LinkedSeriesTitle
                  linkedSeries={[{ ...linked[0], title: linkedText }]}
                >
                  {titleLink}
                </LinkedSeriesTitle>
              ) : (
                titleLink
              )}
            </div>
          </VirtualTableRowCell>
        );
      });
    }

    visible.forEach((name) => {
      const getText = lines[name];
      const getKey = keys[name];

      if (getText) {
        const values = candidates.map(({ work, file, files }) =>
          getText(work, file, files)
        );
        const text = toLines(values);

        candidates
          .filter((_, index) => hasBreak(values[index]))
          .forEach(({ work }) => addSample(work, name));

        if (text) {
          cells[name] = [
            <VirtualTableRowCell key={name} className={rowStyles.cell}>
              <span className={rowStyles.sizerLines}>{text}</span>
            </VirtualTableRowCell>,
          ];
        }
      }

      if (getKey) {
        const first = new Map<string, Work>();

        candidates.forEach(({ work, file, files }) => {
          const value = getKey(work, file, files);
          const key = value ? JSON.stringify(value) : '';

          if (key && !first.has(key)) {
            first.set(key, work);
          }
        });

        first.forEach((work) => addSample(work, name));
      }
    });

    const lineRows = Math.max(0, ...Object.values(cells).map((c) => c.length));

    return { visible, childIds, cells, samples, lineRows };
  }, [
    chapterTerm,
    childWorksByParentId,
    columns,
    expandedWorkIds,
    ordering,
    seriesId,
    seriesMonitored,
    seriesTitle,
    seriesType,
    shortDateFormat,
    showRelativeDates,
    timeFormat,
    workFiles,
    works,
  ]);

  return (
    <div className={styles.sizer} aria-hidden={true}>
      {Array.from({ length: lineRows }, (_, index) => (
        <VirtualTableRow key={`line-${index}`} className={groupingStyles.row}>
          {visible.map((name) => cells[name]?.[index] ?? <div key={name} />)}
        </VirtualTableRow>
      ))}

      {[...samples].map(([work, sizerColumns]) =>
        childIds.has(work.id) ? (
          <WorkRow
            key={`work-${work.id}`}
            columns={columns}
            sizerColumns={sizerColumns}
            {...work}
            isChild={true}
            onMonitorWorkPress={onMonitorWorkPress}
          />
        ) : (
          <WorkRowGroup
            key={`work-${work.id}`}
            columns={columns}
            sizerColumns={sizerColumns}
            {...work}
            childWorks={childWorksByParentId.get(work.id) ?? NO_CHILD_WORKS}
            isExpanded={false}
            isSaving={false}
            lastToggledChildWorks={lastToggledChildWorks}
            onExpandPress={onExpandPress}
            onMonitorWorkPress={onMonitorWorkPress}
          />
        )
      )}
    </div>
  );
}

export default memo(WorkTableSizer);
