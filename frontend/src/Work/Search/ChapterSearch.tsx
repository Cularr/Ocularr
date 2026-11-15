import React, { RefObject, useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import { icons, kinds, sizes } from 'Helpers/Props';
import InteractiveSearch from 'InteractiveSearch/InteractiveSearch';
import InteractiveSearchPayload from 'InteractiveSearch/InteractiveSearchPayload';
import translate from 'Utilities/String/translate';
import styles from './ChapterSearch.module.css';

interface ChapterSearchProps {
  workId: number;
  searchPayload: InteractiveSearchPayload;
  isInteractiveSearchOpen: boolean;
  filter: string;
  scrollerRef: RefObject<HTMLDivElement>;
  onInteractiveSearchPress: () => void;
  onModalClose: () => void;
}

function ChapterSearch({
  workId,
  searchPayload,
  isInteractiveSearchOpen,
  filter,
  scrollerRef,
  onInteractiveSearchPress,
  onModalClose,
}: ChapterSearchProps) {
  const executeCommand = useExecuteCommand();

  const handleQuickSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.ChapterSearch,
      workIds: [workId],
    });

    onModalClose();
  }, [workId, executeCommand, onModalClose]);

  if (isInteractiveSearchOpen) {
    return (
      <InteractiveSearch
        searchPayload={searchPayload}
        scrollerRef={scrollerRef}
        filter={filter}
      />
    );
  }

  return (
    <div>
      <div className={styles.buttonContainer}>
        <Button
          className={styles.button}
          size={sizes.LARGE}
          onPress={handleQuickSearchPress}
        >
          <Icon className={styles.buttonIcon} name={icons.QUICK} />

          {translate('QuickSearch')}
        </Button>
      </div>

      <div className={styles.buttonContainer}>
        <Button
          className={styles.button}
          kind={kinds.PRIMARY}
          size={sizes.LARGE}
          onPress={onInteractiveSearchPress}
        >
          <Icon className={styles.buttonIcon} name={icons.INTERACTIVE} />

          {translate('InteractiveSearch')}
        </Button>
      </div>
    </div>
  );
}

export default ChapterSearch;
