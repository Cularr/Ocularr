import React, { useCallback, useState } from 'react';
import Link from 'Components/Link/Link';
import Popover from 'Components/Tooltip/Popover';
import Series from 'Series/Series';
import translate from 'Utilities/String/translate';
import ChapterTitleLink from 'Work/ChapterTitleLink';
import formatWorkNumber from 'Work/formatWorkNumber';
import getWorkTitleFallback from 'Work/getWorkTitleFallback';
import Work from 'Work/Work';
import WorkDetailsModal from 'Work/WorkDetailsModal';
import styles from './ChapterTitleCellContent.module.css';

interface WorkLinkProps {
  work: Work;
  fallback: string;
  onPress: (work: Work) => void;
}

function WorkLink({ work, fallback, onPress }: WorkLinkProps) {
  const handlePress = useCallback(() => {
    onPress(work);
  }, [work, onPress]);

  return (
    <Link className={styles.link} onPress={handlePress}>
      {work.title || fallback}
    </Link>
  );
}

interface ChapterTitleCellContentProps {
  works: Work[];
  isMultiVolume: boolean;
  series?: Series;
}

export default function ChapterTitleCellContent({
  works,
  isMultiVolume,
  series,
}: ChapterTitleCellContentProps) {
  const [selectedWork, setSelectedWork] = useState<Work | null>(null);
  const [isDetailsModalOpen, setIsDetailsModalOpen] = useState(false);

  const handleWorkPress = useCallback((work: Work) => {
    setSelectedWork(work);
    setIsDetailsModalOpen(true);
  }, []);

  const handleModalClose = useCallback(() => {
    setIsDetailsModalOpen(false);
  }, []);

  if (works.length === 0 || !series) {
    return '-';
  }

  if (works.length === 1) {
    const work = works[0];

    return (
      <ChapterTitleLink
        workId={work.id}
        seriesId={series.id}
        chapterTitle={work.title}
        fallback={getWorkTitleFallback(work, series.chapterTerm, series.title)}
        workEntity="works"
      />
    );
  }

  const modalWork = selectedWork ?? works[0];

  return (
    <>
      <Popover
        anchor={
          <span className={styles.multiple}>{translate('MultipleWorks')}</span>
        }
        title={translate('WorkTitles')}
        body={
          <>
            {works.map((work) => {
              return (
                <div key={work.id} className={styles.row}>
                  <div className={styles.chapterNumber}>
                    {formatWorkNumber(
                      work,
                      isMultiVolume,
                      series.chapterTerm,
                      series.title
                    )}
                  </div>

                  <WorkLink
                    work={work}
                    fallback={getWorkTitleFallback(
                      work,
                      series.chapterTerm,
                      series.title
                    )}
                    onPress={handleWorkPress}
                  />
                </div>
              );
            })}
          </>
        }
        position="right"
      />

      <WorkDetailsModal
        isOpen={isDetailsModalOpen}
        workId={modalWork.id}
        seriesId={series.id}
        chapterTitle={modalWork.title}
        workEntity="works"
        onModalClose={handleModalClose}
      />
    </>
  );
}
