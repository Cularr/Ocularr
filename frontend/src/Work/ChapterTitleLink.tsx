import React, { useCallback, useState } from 'react';
import Link from 'Components/Link/Link';
import { WorkEntity } from 'Work/useWork';
import WorkDetailsModal from 'Work/WorkDetailsModal';
import LastChapterType from './LastChapterType';
import styles from './ChapterTitleLink.module.css';

interface ChapterTitleLinkProps {
  workId: number;
  seriesId: number;
  workEntity: WorkEntity;
  chapterTitle?: string;
  fallback?: string;
  lastChapterType?: string;
}

function ChapterTitleLink(props: ChapterTitleLinkProps) {
  const { chapterTitle, fallback, lastChapterType, ...otherProps } = props;
  const [isDetailsModalOpen, setIsDetailsModalOpen] = useState(false);
  const handleLinkPress = useCallback(() => {
    setIsDetailsModalOpen(true);
  }, [setIsDetailsModalOpen]);
  const handleModalClose = useCallback(() => {
    setIsDetailsModalOpen(false);
  }, [setIsDetailsModalOpen]);

  return (
    <div className={styles.container}>
      <Link className={styles.link} onPress={handleLinkPress}>
        {chapterTitle || fallback}
      </Link>

      {lastChapterType ? (
        <LastChapterType lastChapterType={lastChapterType} />
      ) : null}

      <WorkDetailsModal
        isOpen={isDetailsModalOpen}
        chapterTitle={chapterTitle}
        {...otherProps}
        onModalClose={handleModalClose}
      />
    </div>
  );
}

export default ChapterTitleLink;
