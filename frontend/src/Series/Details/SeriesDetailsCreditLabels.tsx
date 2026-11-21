import React from 'react';
import Label from 'Components/Label';
import Tooltip from 'Components/Tooltip/Tooltip';
import { icons, kinds, sizes, tooltipPositions } from 'Helpers/Props';
import Series from 'Series/Series';
import getCreatorNames, {
  formatCreatorNames,
  getMainCreatorNames,
} from 'Utilities/Series/getCreatorNames';
import { getPublisherNames } from 'Utilities/Series/getPublisher';
import translate from 'Utilities/String/translate';
import SeriesDetailsCredits, { Credit } from './SeriesDetailsCredits';

interface CreditLabelProps {
  className: string;
  textClassName: string;
  title: string;
  icon: (typeof icons)[keyof typeof icons];
  text: string;
  credits: Credit[];
}

function CreditLabel({
  className,
  textClassName,
  title,
  icon,
  text,
  credits,
}: CreditLabelProps) {
  return (
    <Tooltip
      anchor={
        <Label
          className={className}
          title={title}
          size={sizes.LARGE}
          icon={icon}
          interactive={true}
        >
          <span className={textClassName}>{text}</span>
        </Label>
      }
      contentRole="dialog"
      tooltip={<SeriesDetailsCredits credits={credits} />}
      kind={kinds.DEFAULT}
      position={tooltipPositions.BOTTOM}
    />
  );
}

interface SeriesDetailsCreditLabelsProps {
  className: string;
  textClassName: string;
  series: Series;
}

function SeriesDetailsCreditLabels({
  className,
  textClassName,
  series,
}: SeriesDetailsCreditLabelsProps) {
  const { creators = [] } = series;
  const writers = getCreatorNames(creators, 'story');
  const artists = getCreatorNames(creators, 'art');
  const creatorLabel = formatCreatorNames(getMainCreatorNames(creators));

  const originalPublishers = getPublisherNames(series, 'original');
  const englishPublishers = getPublisherNames(series, 'english');
  const otherPublishers = getPublisherNames(series, 'other');
  const publisher =
    originalPublishers[0] ?? englishPublishers[0] ?? otherPublishers[0];

  return (
    <>
      {creatorLabel ? (
        <CreditLabel
          className={className}
          textClassName={textClassName}
          title={translate('Creators')}
          icon={icons.CREATORS}
          text={creatorLabel}
          credits={[
            { label: translate('Writer'), values: writers },
            { label: translate('Artist'), values: artists },
          ]}
        />
      ) : null}

      {publisher ? (
        <CreditLabel
          className={className}
          textClassName={textClassName}
          title={translate('Publisher')}
          icon={icons.NETWORK}
          text={publisher}
          credits={[
            { label: translate('Original'), values: originalPublishers },
            { label: translate('English'), values: englishPublishers },
            { label: translate('Other'), values: otherPublishers },
          ]}
        />
      ) : null}
    </>
  );
}

export default SeriesDetailsCreditLabels;
